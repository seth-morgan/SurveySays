using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SurveySays.Data;
using SurveySays.Models.DbModels;
using SurveySays.Services;

namespace SurveySays.Tests;

/// <summary>
/// Host tests for admin categorization review, leftover answers, and approve-before-save.
/// </summary>
public class CategorizationApprovalTests : IClassFixture<CategorizationWebApplicationFactory>, IAsyncLifetime
{
    private readonly CategorizationWebApplicationFactory factory;

    public CategorizationApprovalTests(CategorizationWebApplicationFactory factory)
    {
        this.factory = factory;
    }

    public async Task InitializeAsync()
    {
        await factory.InitializeAsync();
        factory.Groq.Reset();
    }

    public Task DisposeAsync()
    {
        return Task.CompletedTask;
    }

    [Fact]
    public async Task ExecuteCategorization_Anonymous_IsRejected()
    {
        var seed = await SeedPendingQuestionAsync(3);
        using var client = factory.CreateAuthenticatedClient();

        var content = await AntiforgeryTestHelper.CreateFormAsync(
            client,
            "/Identity/Account/Login",
            [
                new("questionId", seed.QuestionId.ToString())
            ]);

        var response = await client.PostAsync("/Admin/ExecuteCategorization", content);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(0, factory.Groq.CallCount);
        await AssertNoCategorizationWritesAsync(seed);
    }

    [Fact]
    public async Task ExecuteCategorization_Player_IsForbidden()
    {
        var seed = await SeedPendingQuestionAsync(3);
        using var client = factory.CreateAuthenticatedClient(
            factory.PlayerUserId,
            FamilyFeudWebApplicationFactory.PlayerEmail,
            "User");

        var categorizePage = await client.GetAsync($"/Admin/Categorize?questionId={seed.QuestionId}");
        Assert.Equal(HttpStatusCode.Forbidden, categorizePage.StatusCode);

        var content = await AntiforgeryTestHelper.CreateFormAsync(
            client,
            "/Identity/Account/Login",
            [
                new("questionId", seed.QuestionId.ToString())
            ]);

        var response = await client.PostAsync("/Admin/ExecuteCategorization", content);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(0, factory.Groq.CallCount);
        await AssertNoCategorizationWritesAsync(seed);
    }

    [Fact]
    public async Task ExecuteCategorization_Failure_ShowsErrorAndDoesNotWriteDatabase()
    {
        var seed = await SeedPendingQuestionAsync(3);
        factory.Groq.ExceptionToThrow = new InvalidOperationException("Groq is not configured.");

        using var client = CreateAdminClient();
        var response = await PostExecuteAsync(client, seed.QuestionId);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal($"/Admin/Categorize?questionId={seed.QuestionId}", response.Headers.Location?.OriginalString);

        var categorizePage = await client.GetAsync(response.Headers.Location);
        categorizePage.EnsureSuccessStatusCode();
        var html = await categorizePage.Content.ReadAsStringAsync();
        Assert.Contains("Categorization failed: Groq is not configured.", html);
        await AssertNoCategorizationWritesAsync(seed);
    }

    [Fact]
    public async Task ExecuteCategorization_Admin_CachesProposalWithoutWritingDatabase()
    {
        var seed = await SeedPendingQuestionAsync(3);
        factory.Groq.Result = CreateProposal(seed.ResponseIds, unassignedIds: [seed.ResponseIds[2]]);

        using var client = CreateAdminClient();
        var response = await PostExecuteAsync(client, seed.QuestionId);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("/Admin/Approve?proposalId=", response.Headers.Location?.OriginalString);
        Assert.Equal(1, factory.Groq.CallCount);
        await AssertNoCategorizationWritesAsync(seed);
    }

    [Fact]
    public async Task Approve_ShowsHowManyPendingResponsesWereLeftUnassigned()
    {
        var seed = await SeedPendingQuestionAsync(3);
        factory.Groq.Result = CreateProposal(seed.ResponseIds, unassignedIds: [seed.ResponseIds[2]]);

        using var client = CreateAdminClient();
        var executeResponse = await PostExecuteAsync(client, seed.QuestionId);
        var approveUrl = executeResponse.Headers.Location?.OriginalString;
        Assert.False(string.IsNullOrWhiteSpace(approveUrl));

        var approvePage = await client.GetAsync(approveUrl);
        approvePage.EnsureSuccessStatusCode();
        var html = await approvePage.Content.ReadAsStringAsync();

        Assert.Contains("pending response was", html);
        Assert.Contains("left unassigned.", html);
        Assert.Contains(seed.Answers[2], html);
        await AssertNoCategorizationWritesAsync(seed);
    }

    [Fact]
    public async Task ConfirmApproval_SavesAssignedResponsesAndLeavesUnassignedPending()
    {
        var seed = await SeedPendingQuestionAsync(3);
        factory.Groq.Result = CreateProposal(seed.ResponseIds, unassignedIds: [seed.ResponseIds[2]]);

        using var client = CreateAdminClient();
        var executeResponse = await PostExecuteAsync(client, seed.QuestionId);
        var proposalId = ReadProposalId(executeResponse.Headers.Location?.OriginalString);

        var approvePage = await client.GetAsync($"/Admin/Approve?proposalId={proposalId}");
        approvePage.EnsureSuccessStatusCode();
        var html = await approvePage.Content.ReadAsStringAsync();
        var token = AntiforgeryTestHelper.GetRequestVerificationToken(html);

        var confirm = await client.PostAsync(
            "/Admin/ConfirmApproval",
            new FormUrlEncodedContent(
            [
                new("__RequestVerificationToken", token),
                new("proposalId", proposalId.ToString())
            ]));

        Assert.Equal(HttpStatusCode.Redirect, confirm.StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var assignedIds = await db.ResponseCategoryAssignments
            .Where(assignment => seed.ResponseIds.Contains(assignment.ResponseId))
            .Select(assignment => assignment.ResponseId)
            .ToListAsync();

        Assert.Equal(2, assignedIds.Count);
        Assert.Contains(seed.ResponseIds[0], assignedIds);
        Assert.Contains(seed.ResponseIds[1], assignedIds);
        Assert.DoesNotContain(seed.ResponseIds[2], assignedIds);
        Assert.Equal(1, await db.CanonicalCategories.CountAsync(category => category.QuestionId == seed.QuestionId));
    }

    [Fact]
    public async Task Reject_DiscardsProposalWithoutWritingDatabase()
    {
        var seed = await SeedPendingQuestionAsync(3);
        factory.Groq.Result = CreateProposal(seed.ResponseIds, unassignedIds: [seed.ResponseIds[2]]);

        using var client = CreateAdminClient();
        var executeResponse = await PostExecuteAsync(client, seed.QuestionId);
        var proposalId = ReadProposalId(executeResponse.Headers.Location?.OriginalString);

        var approvePage = await client.GetAsync($"/Admin/Approve?proposalId={proposalId}");
        approvePage.EnsureSuccessStatusCode();
        var html = await approvePage.Content.ReadAsStringAsync();
        var token = AntiforgeryTestHelper.GetRequestVerificationToken(html);

        var reject = await client.PostAsync(
            "/Admin/Reject",
            new FormUrlEncodedContent(
            [
                new("__RequestVerificationToken", token),
                new("proposalId", proposalId.ToString())
            ]));

        Assert.Equal(HttpStatusCode.Redirect, reject.StatusCode);
        await AssertNoCategorizationWritesAsync(seed);
    }

    private HttpClient CreateAdminClient()
    {
        return factory.CreateAuthenticatedClient(
            factory.AdminUserId,
            FamilyFeudWebApplicationFactory.AdminEmail,
            "Admin",
            "User");
    }

    private static async Task<HttpResponseMessage> PostExecuteAsync(HttpClient client, int questionId)
    {
        var content = await AntiforgeryTestHelper.CreateFormAsync(
            client,
            $"/Admin/Categorize?questionId={questionId}",
            [
                new("questionId", questionId.ToString())
            ]);

        return await client.PostAsync("/Admin/ExecuteCategorization", content);
    }

    private static CategorizationResultDto CreateProposal(int[] responseIds, int[] unassignedIds)
    {
        var assignedIds = responseIds.Except(unassignedIds).ToList();
        return new CategorizationResultDto
        {
            Categories =
            [
                new ProposedCategoryDto
                {
                    CategoryName = "Fruit",
                    IsNew = true,
                    AssignedResponseIds = assignedIds
                }
            ],
            UnassignedResponseIds = unassignedIds.ToList(),
            RawJson = """{"assignments":[]}"""
        };
    }

    private async Task<SeededPendingQuestion> SeedPendingQuestionAsync(int responseCount)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var question = new Question
        {
            Prompt = $"Name a fruit {Guid.NewGuid():N}",
            Status = QuestionStatus.Approved,
            AuthorId = factory.AdminUserId,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };
        db.Questions.Add(question);
        await db.SaveChangesAsync();

        var responseIds = new int[responseCount];
        var answers = new string[responseCount];

        for (var i = 0; i < responseCount; i++)
        {
            var answerer = new ApplicationUser
            {
                UserName = $"categorize-{question.Id}-{i}@surveysays.test",
                Email = $"categorize-{question.Id}-{i}@surveysays.test",
                EmailConfirmed = true
            };
            db.Users.Add(answerer);
            await db.SaveChangesAsync();

            answers[i] = $"pending answer {i + 1}";
            var response = new Response
            {
                QuestionId = question.Id,
                UserId = answerer.Id,
                AnswerText = answers[i]
            };
            db.Responses.Add(response);
            await db.SaveChangesAsync();
            responseIds[i] = response.Id;
        }

        return new SeededPendingQuestion(question.Id, responseIds, answers);
    }

    private async Task AssertNoCategorizationWritesAsync(SeededPendingQuestion seed)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        Assert.Equal(0, await db.CanonicalCategories.CountAsync(category => category.QuestionId == seed.QuestionId));
        Assert.Equal(
            0,
            await db.ResponseCategoryAssignments.CountAsync(assignment => seed.ResponseIds.Contains(assignment.ResponseId)));
    }

    private static Guid ReadProposalId(string? approveUrl)
    {
        Assert.False(string.IsNullOrWhiteSpace(approveUrl));
        var query = approveUrl.Split('?', 2)[1];
        var value = query.Split('=', 2)[1];
        return Guid.Parse(value);
    }

    private sealed record SeededPendingQuestion(int QuestionId, int[] ResponseIds, string[] Answers);
}
