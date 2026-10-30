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
}