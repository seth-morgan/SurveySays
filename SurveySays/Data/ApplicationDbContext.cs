using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SurveySays.Models.DbModels;

namespace SurveySays.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Demographic> Demographics { get; set; }

    public DbSet<Question> Questions { get; set; }

    public DbSet<Response> Responses => Set<Response>();
    public DbSet<CanonicalCategory> CanonicalCategories => Set<CanonicalCategory>();
    public DbSet<ResponseCategoryAssignment> ResponseCategoryAssignments => Set<ResponseCategoryAssignment>();

    public DbSet<OrderingGameAttempt> OrderingGameAttempts => Set<OrderingGameAttempt>();

    public DbSet<FamilyFeudRound> FamilyFeudRounds => Set<FamilyFeudRound>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Response>()
            .HasIndex(r => new { r.QuestionId, r.UserId })
            .IsUnique();

        builder.Entity<CanonicalCategory>()
            .HasIndex(c => new { c.QuestionId, c.Name })
            .IsUnique();

        builder.Entity<ResponseCategoryAssignment>()
            .HasIndex(a => a.ResponseId)
            .IsUnique();

        builder.Entity<OrderingGameAttempt>()
        .HasOne<ApplicationUser>()
        .WithMany()
        .HasForeignKey(a => a.PlayerId)
        .OnDelete(DeleteBehavior.Cascade);

        // Deleting a player removes their rounds. Question deletion cascades through the required Question relationship.
        builder.Entity<FamilyFeudRound>()
        .HasOne<ApplicationUser>()
        .WithMany()
        .HasForeignKey(round => round.PlayerId)
        .OnDelete(DeleteBehavior.Cascade);
    }
}