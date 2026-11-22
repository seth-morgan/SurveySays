using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using SurveySays.Data;

namespace SurveySays.Models.DbModels;

[Index(nameof(ApplicationUserId), IsUnique = true)]
public class Demographic
{
    public int Id { get; set; }

    [Required]
    [ForeignKey(nameof(ApplicationUser))]
    public string ApplicationUserId { get; set; } = string.Empty;

    public ApplicationUser ApplicationUser { get; set; } = null!;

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

    public bool? CurrentStudent { get; set; }

    [MaxLength(100)]
    public string? FieldOfStudy { get; set; }

    public bool? HadPartTimeJob { get; set; }

    public bool? HadFullTimeJob { get; set; }

    public int? NumberOfYearsWorked { get; set; }

    public bool? Retired { get; set; }

    public OpSystem? UserOS { get; set; }

    public PhoneType? PrimaryPhoneType { get; set; }

    public bool? Gamer { get; set; }

    public Handedness? Handedness { get; set; }

    public FamilyFinancialSituation? FamilyFinancialsGrowingUp { get; set; }

    public RelationshipStatus? RelationshipOrMarriageStatus { get; set; }

    public void CopyValuesFrom(Demographic source)
    {
        BirthYear = source.BirthYear;
        Country = source.Country;
        HighestEducation = source.HighestEducation;
        YourHairColor = source.YourHairColor;
        Gender = source.Gender;
        StateOrProvince = source.StateOrProvince;
        CommunityType = source.CommunityType;
        NumOfCountriesLivedIn = source.NumOfCountriesLivedIn;
        PetPerson = source.PetPerson;
        NumOfSiblings = source.NumOfSiblings;
        BirthOrder = source.BirthOrder;
        MethodOfTransport = source.MethodOfTransport;
        CurrentStudent = source.CurrentStudent;
        FieldOfStudy = source.FieldOfStudy;
        HadPartTimeJob = source.HadPartTimeJob;
        HadFullTimeJob = source.HadFullTimeJob;
        NumberOfYearsWorked = source.NumberOfYearsWorked;
        Retired = source.Retired;
        UserOS = source.UserOS;
        PrimaryPhoneType = source.PrimaryPhoneType;
        Gamer = source.Gamer;
        Handedness = source.Handedness;
        FamilyFinancialsGrowingUp = source.FamilyFinancialsGrowingUp;
        RelationshipOrMarriageStatus = source.RelationshipOrMarriageStatus;
    }
}