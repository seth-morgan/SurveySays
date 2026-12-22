using System.Net;
using Microsoft.Extensions.DependencyInjection;
using SurveySays.Data;
using SurveySays.Models;
using SurveySays.Models.DbModels;

namespace SurveySays.Tests;

/// <summary>
/// Host tests for Family Feud form posts, ownership, and admin curation.
/// </summary>
public class FamilyFeudAuthorizationTests : IClassFixture<FamilyFeudWebApplicationFactory>, IAsyncLifetime
{
    private readonly FamilyFeudWebApplicationFactory factory;

    public FamilyFeudAuthorizationTests(FamilyFeudWebApplicationFactory factory)
    {
        this.factory = factory;
    }

    public async Task InitializeAsync()
    {
        await factory.InitializeAsync();
    }

    public Task DisposeAsync()
    {
        return Task.CompletedTask;
    }

    [Fact]
    public async Task Guess_AnonymousPost_IsRejected()
    {
        var seed = await SeedRoundAsync(factory.PlayerUserId, active: true);
        using var client = factory.CreateAuthenticatedClient();

        var content = await AntiforgeryTestHelper.CreateFormAsync(
            client,
            "/Identity/Account/Login",
            [
                new("RoundId", seed.RoundId.ToString()),
                new("Guess", "Apple")
            ]);

        var response = await client.PostAsync("/FamilyFeud/Guess", content);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var round = await db.FamilyFeudRounds.FindAsync(seed.RoundId);
        Assert.NotNull(round);
        Assert.Equal(0, round.Score);
        Assert.Equal(0, round.StrikeCount);
        Assert.Empty(round.RevealedCategoryIds);
    }

    [Fact]
    public async Task Guess_OwnerMatch_UpdatesScore()
    {
        var seed = await SeedRoundAsync(factory.PlayerUserId, active: true);
        using var client = factory.CreateAuthenticatedClient(
            factory.PlayerUserId,
            FamilyFeudWebApplicationFactory.PlayerEmail,
            "User");

        var content = await AntiforgeryTestHelper.CreateFormAsync(
            client,
            "/FamilyFeud",
            [
                new("RoundId", seed.RoundId.ToString()),
                new("Guess", "Apple")
            ]);

        var response = await client.PostAsync("/FamilyFeud/Guess", content);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/FamilyFeud", response.Headers.Location?.OriginalString);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var round = await db.FamilyFeudRounds.FindAsync(seed.RoundId);
        Assert.NotNull(round);
        Assert.Equal(10, round.Score);
        Assert.Equal(0, round.StrikeCount);
        Assert.Equal([seed.CategoryIds[0]], round.RevealedCategoryIds);
        Assert.Equal(FamilyFeudRoundStatus.InProgress, round.Status);
    }

    [Fact]
    public async Task Guess_EmptyInput_DoesNotChangeRound()
    {
        var seed = await SeedRoundAsync(factory.PlayerUserId, active: true);
        using var client = factory.CreateAuthenticatedClient(
            factory.PlayerUserId,
            FamilyFeudWebApplicationFactory.PlayerEmail,
            "User");

        var content = await AntiforgeryTestHelper.CreateFormAsync(
            client,
            "/FamilyFeud",
            [
                new("RoundId", seed.RoundId.ToString()),
                new("Guess", "   ")
            ]);

        var response = await client.PostAsync("/FamilyFeud/Guess", content);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var round = await db.FamilyFeudRounds.FindAsync(seed.RoundId);
        Assert.NotNull(round);
        Assert.Equal(0, round.Score);
        Assert.Equal(0, round.StrikeCount);
        Assert.Empty(round.RevealedCategoryIds);
        Assert.Empty(round.WrongGuesses);
    }

    [Fact]
    public async Task Guess_OtherUser_IsForbiddenAndLeavesRoundUnchanged()
    {
        var seed = await SeedRoundAsync(factory.PlayerUserId, active: true);
        using var client = factory.CreateAuthenticatedClient(
            factory.OtherUserId,
            FamilyFeudWebApplicationFactory.OtherEmail,
            "User");

        var content = await AntiforgeryTestHelper.CreateFormAsync(
            client,
            "/FamilyFeud",
            [
                new("RoundId", seed.RoundId.ToString()),
                new("Guess", "Apple")
            ]);

        var response = await client.PostAsync("/FamilyFeud/Guess", content);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var round = await db.FamilyFeudRounds.FindAsync(seed.RoundId);
        Assert.NotNull(round);
        Assert.Equal(0, round.Score);
        Assert.Equal(0, round.StrikeCount);
        Assert.Empty(round.RevealedCategoryIds);
    }

    [Fact]
    public async Task Guess_UnknownRound_ReturnsNotFound()
    {
        using var client = factory.CreateAuthenticatedClient(
            factory.PlayerUserId,
            FamilyFeudWebApplicationFactory.PlayerEmail,
            "User");

        var content = await AntiforgeryTestHelper.CreateFormAsync(
            client,
            "/FamilyFeud",
            [
                new("RoundId", "999999"),
                new("Guess", "Apple")
            ]);

        var response = await client.PostAsync("/FamilyFeud/Guess", content);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Manage_NonAdmin_IsForbidden()
    {
        using var client = factory.CreateAuthenticatedClient(
            factory.PlayerUserId,
            FamilyFeudWebApplicationFactory.PlayerEmail,
            "User");

        var response = await client.GetAsync("/FamilyFeud/Manage");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Activate_Admin_ClearsPreviousActiveFlag()
    {
        var first = await SeedEligibleQuestionAsync("First Family Feud question?");
        var second = await SeedEligibleQuestionAsync("Second Family Feud question?");

        using var scopeBefore = factory.Services.CreateScope();
        var dbBefore = scopeBefore.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var firstQuestion = await dbBefore.Questions.FindAsync(first.QuestionId);
        var secondQuestion = await dbBefore.Questions.FindAsync(second.QuestionId);
        Assert.NotNull(firstQuestion);
        Assert.NotNull(secondQuestion);
        firstQuestion.IsFamilyFeudActive = true;
        secondQuestion.IsFamilyFeudActive = false;
        await dbBefore.SaveChangesAsync();

        using var client = factory.CreateAuthenticatedClient(
            factory.AdminUserId,
            FamilyFeudWebApplicationFactory.AdminEmail,
            "Admin",
            "User");

        var content = await AntiforgeryTestHelper.CreateFormAsync(
            client,
            "/FamilyFeud/Manage",
            [new("questionId", second.QuestionId.ToString())]);

        var response = await client.PostAsync("/FamilyFeud/Activate", content);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/FamilyFeud/Manage", response.Headers.Location?.OriginalString);

        using var scopeAfter = factory.Services.CreateScope();
        var dbAfter = scopeAfter.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var updatedFirst = await dbAfter.Questions.FindAsync(first.QuestionId);
        var updatedSecond = await dbAfter.Questions.FindAsync(second.QuestionId);
        Assert.NotNull(updatedFirst);
        Assert.NotNull(updatedSecond);
        Assert.False(updatedFirst.IsFamilyFeudActive);
        Assert.True(updatedSecond.IsFamilyFeudActive);
        Assert.False(updatedSecond.IsOrderingGameActive);
    }

    private async Task<SeededRound> SeedRoundAsync(string playerId, bool active)
    {
        var question = await SeedEligibleQuestionAsync("Name a fruit.");
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var storedQuestion = await db.Questions.FindAsync(question.QuestionId);
        Assert.NotNull(storedQuestion);
        storedQuestion.IsFamilyFeudActive = active;

        var now = DateTime.UtcNow;
        var round = new FamilyFeudRound
        {
            PlayerId = playerId,
            QuestionId = question.QuestionId,
            BoardCategoryIds = question.CategoryIds,
            BoardPointValues = [10, 20, 30, 40, 50],
            RevealedCategoryIds = [],
            WrongGuesses = [],
            Score = 0,
            StrikeCount = 0,
            Status = FamilyFeudRoundStatus.InProgress,
            StartedAtUtc = now,
            UpdatedAtUtc = now
        };

        db.FamilyFeudRounds.Add(round);
        await db.SaveChangesAsync();

        return new SeededRound(round.Id, question.QuestionId, question.CategoryIds);
    }

    private async Task<SeededQuestion> SeedEligibleQuestionAsync(string prompt)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var question = new Question
        {
            Prompt = prompt,
            Status = QuestionStatus.Approved,
            AuthorId = factory.AdminUserId,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow,
            IsFamilyFeudActive = false,
            IsOrderingGameActive = false
        };

        db.Questions.Add(question);
        await db.SaveChangesAsync();

        var names = new[] { "Apple", "Banana", "Cherry", "Date", "Elderberry" };
        var categoryIds = new int[names.Length];
        for (var i = 0; i < names.Length; i++)
        {
            var category = new CanonicalCategory
            {
                QuestionId = question.Id,
                Name = names[i]
            };
            db.CanonicalCategories.Add(category);
            await db.SaveChangesAsync();
            categoryIds[i] = category.Id;

            // One response per user per question. Each top-five category needs its own answerer.
            var answerer = new ApplicationUser
            {
                UserName = $"answerer-{question.Id}-{i}@familyfeud.test",
                Email = $"answerer-{question.Id}-{i}@familyfeud.test",
                EmailConfirmed = true
            };
            db.Users.Add(answerer);
            await db.SaveChangesAsync();

            var response = new Response
            {
                QuestionId = question.Id,
                UserId = answerer.Id,
                AnswerText = names[i]
            };
            db.Responses.Add(response);
            await db.SaveChangesAsync();

            db.ResponseCategoryAssignments.Add(new ResponseCategoryAssignment
            {
                ResponseId = response.Id,
                CanonicalCategoryId = category.Id
            });
            await db.SaveChangesAsync();
        }

        return new SeededQuestion(question.Id, categoryIds);
    }

    private sealed record SeededRound(int RoundId, int QuestionId, int[] CategoryIds);

    private sealed record SeededQuestion(int QuestionId, int[] CategoryIds);
}
