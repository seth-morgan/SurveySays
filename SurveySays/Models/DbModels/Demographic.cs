using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using SurveySays.Data;

namespace SurveySays.Models.DbModels;

/// <summary>
/// Stores the demographic information belonging to one application user.
/// Each user can have at most one demographic record.
/// </summary>
[Index(nameof(ApplicationUserId), IsUnique = true)]
public class Demographic
{
    /// <summary>Gets or sets the database identifier for the demographic record.</summary>
    public int Id { get; set; }

    /// <summary>Gets or sets the Identity user identifier that owns this record.</summary>
    [Required]
    [ForeignKey(nameof(ApplicationUser))]
    public string ApplicationUserId { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the Identity user who owns this demographic record.
    /// </summary>
    public ApplicationUser ApplicationUser { get; set; } = null!;

    // Required Core Demographics
    [Required]
    public int? BirthYear { get; set; }

    [Required]
    [MaxLength(DemographicConstraints.CountryMaxLength) 
     , MinLength(DemographicConstraints.CountryMinLength)]
    public string Country { get; set; } = string.Empty;

    [Required]
    public EducationLevel HighestEducation { get; set; }

    [Required]
    public HairColor YourHairColor { get; set; }

    public Gender? Gender { get; set; }

    // Current Location and Living
    [MaxLength(DemographicConstraints.StateOrProvinceMaxLength)]
    public string? StateOrProvince { get; set; }

    public CommunityType? CommunityType { get; set; }

    [Range(DemographicConstraints.CountriesMinAmount, DemographicConstraints.CountriesMaxAmount)]
    public int? NumOfCountriesLivedIn { get; set; }

    public bool? PetPerson { get; set; }

    [Range(DemographicConstraints.SiblingsMinAmount, DemographicConstraints.SiblingsMaxAmount)]
    public int? NumOfSiblings { get; set; }

    [Range(DemographicConstraints.BirthOrderMin, DemographicConstraints.BirthOrderMax)]
    public int? BirthOrder { get; set; }

    public TransportMethod? MethodOfTransport { get; set; }

    // Education and Work Experience
    public bool? CurrentStudent { get; set; }

    [MaxLength(100)]
    public string? FieldOfStudy { get; set; }

    public bool? HadPartTimeJob { get; set; }

    public bool? HadFullTimeJob { get; set; }

    public int? NumberOfYearsWorked { get; set; }

    public bool? Retired { get; set; }

    // Technology and Personal Characteristics
    public OpSystem? UserOS { get; set; }

    public PhoneType? PrimaryPhoneType { get; set; }

    public bool? Gamer { get; set; }

    public Handedness? Handedness { get; set; }

    // Very Optional Fields
    public FamilyFinancialSituation? FamilyFinancialsGrowingUp { get; set; }

    public RelationshipStatus? RelationshipOrMarriageStatus { get; set; }
}