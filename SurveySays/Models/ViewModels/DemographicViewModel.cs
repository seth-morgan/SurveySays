using System.ComponentModel.DataAnnotations;
using SurveySays.Models.DbModels;

public enum HairColor
{
    Brown,
    Black, 
    Blonde,
    Red,
    White,
    Other
}

public enum Gender
{
    Male,

    Female,

    [Display(Name = "Non-binary")]
    NonBinary,

    [Display(Name = "Gender Fluid")]
    GenderFluid,

    [Display(Name = "Gender Queer")]
    GenderQueer,

    Agender,

    [Display(Name = "Prefer not to say")]
    PreferNotToSay,

    [Display(Name = "Prefer to self-describe")]
    SelfDescribe
}

public enum EducationLevel
{
    [Display(Name = "No formal education")]
    NoFormalEducation,

    [Display(Name = "High school")]
    HighSchool,

    [Display(Name = "Some college")]
    SomeCollege,

    [Display(Name = "Associate degree")]
    AssociateDegree,

    [Display(Name = "Bachelor's degree")]
    BachelorsDegree,

    [Display(Name = "Master's degree")]
    MastersDegree,

    Doctorate,

    [Display(Name = "Professional degree")]
    ProfessionalDegree,
}

public enum CommunityType
{
    Rural,

    Suburban,

    Urban,

    [Display(Name = "Small town")]
    SmallTown,

    Other,

    [Display(Name = "Prefer not to say")]
    PreferNotToSay
}

public enum TransportMethod
{
    [Display(Name = "Personal car")]
    Car,

    Motorcycle,

    [Display(Name = "Public transportation")]
    PublicTransit,

    Bicycle,

    Walking,

    Rideshare,

    Taxi,

    Other,

    [Display(Name = "Prefer not to say")]
    PreferNotToSay
}

public enum OpSystem
{
    Windows,

    [Display(Name = "macOS")]
    MacOS,

    Linux,

    ChromeOS,

    Android,

    [Display(Name = "iOS")]
    IOS,

    Other,

    [Display(Name = "Prefer not to say")]
    PreferNotToSay
}

public enum PhoneType
{
    [Display(Name = "iPhone")]
    IPhone,

    [Display(Name = "Android phone")]
    Android,

    [Display(Name = "Other smartphone")]
    Other,

    [Display(Name = "No phone")]
    None,

    [Display(Name = "Prefer not to say")]
    PreferNotToSay
}

public enum Handedness
{
    [Display(Name = "Right-handed")]
    Right,

    [Display(Name = "Left-handed")]
    Left,

    [Display(Name = "Ambidextrous")]
    Ambidextrous,

    [Display(Name = "Prefer not to say")]
    PreferNotToSay
}

public enum FamilyFinancialSituation
{
    [Display(Name = "Struggling financially")]
    Struggling,

    [Display(Name = "Lower income")]
    LowerIncome,

    [Display(Name = "Lower-middle income")]
    LowerMiddleIncome,

    [Display(Name = "Middle income")]
    MiddleIncome,

    [Display(Name = "Upper-middle income")]
    UpperMiddleIncome,

    Wealthy,

    [Display(Name = "Prefer not to say")]
    PreferNotToSay
}

public enum RelationshipStatus
{
    Single,

    Dating,

    [Display(Name = "In a relationship")]
    InARelationship,

    Engaged,

    Married,

    Separated,

    Divorced,

    Widowed,

    [Display(Name = "Prefer not to say")]
    PreferNotToSay
}

public class DemographicViewModel : IValidatableObject
{
    [Required]
    [Display(Name = "Birth year")]
    public int? BirthYear { get; set; }

    [Required]
    [StringLength(DemographicConstraints.CountryMaxLength, MinimumLength = DemographicConstraints.CountryMinLength)]
    public string Country { get; set; } = string.Empty;

    [Required]
    [EnumDataType(typeof(EducationLevel))]
    [Display(Name = "Highest level of education")]
    public EducationLevel HighestEducation { get; set; }

    [Required]
    [EnumDataType(typeof(HairColor))]
    [Display(Name = "Your Haircolor")]
    public HairColor YourHairColor { get; set; }

    [EnumDataType(typeof(Gender))]
    public Gender? Gender { get; set; }

    // Current Location and Living
    [Display(Name = "State or province")]
    [StringLength(DemographicConstraints.StateOrProvinceMaxLength)]
    public string? StateOrProvince { get; set; }

    [EnumDataType(typeof(CommunityType))]
    [Display(Name = "Type of community")]
    public CommunityType? CommunityType { get; set; }

    [Display(Name = "Number of countries lived in")]
    [Range(DemographicConstraints.CountriesMinAmount, DemographicConstraints.CountriesMaxAmount)]
    public int? NumOfCountriesLivedIn { get; set; }

    [Display(Name = "Do you consider yourself a pet person?")]
    public bool? PetPerson { get; set; }

    [Display(Name = "Number of siblings")]
    [Range(DemographicConstraints.SiblingsMinAmount, DemographicConstraints.SiblingsMaxAmount)]
    public int? NumOfSiblings { get; set; }

    [Display(Name = "Birth order")]
    [Range(DemographicConstraints.BirthOrderMin, DemographicConstraints.BirthOrderMax)]
    public int? BirthOrder { get; set; }

    [EnumDataType(typeof(TransportMethod))]
    [Display(Name = "Primary method of transportation")]
    public TransportMethod? MethodOfTransport { get; set; }

    // Education and Work Experience
    [Display(Name = "Are you currently a student?")]
    public bool? CurrentStudent { get; set; }

    [Display(Name = "Field of study")]
    [StringLength(100)]
    public string? FieldOfStudy { get; set; }

    [Display(Name = "Have you ever had a part-time job?")]
    public bool? HadPartTimeJob { get; set; }

    [Display(Name = "Have you ever had a full-time job?")]
    public bool? HadFullTimeJob { get; set; }

    [Display(Name = "Number of years worked")]
    public int? NumberOfYearsWorked { get; set; }

    [Display(Name = "Are you retired?")]
    public bool? Retired { get; set; }

    // Technology and Personal Characteristics
    [EnumDataType(typeof(OpSystem))]
    [Display(Name = "Primary operating system")]
    public OpSystem? UserOS { get; set; }

    [EnumDataType(typeof(PhoneType))]
    [Display(Name = "Primary phone type")]
    public PhoneType? PrimaryPhoneType { get; set; }

    [Display(Name = "Do you consider yourself a gamer?")]
    public bool? Gamer { get; set; }

    [EnumDataType(typeof(Handedness))]
    [Display(Name = "Handedness")]
    public Handedness? Handedness { get; set; }

    // Very Optional Fields
    [EnumDataType(typeof(FamilyFinancialSituation))]
    [Display(Name = "Financial situation growing up")]
    public FamilyFinancialSituation? FamilyFinancialsGrowingUp { get; set; }

    [EnumDataType(typeof(RelationshipStatus))]
    [Display(Name = "Relationship or marital status")]
    public RelationshipStatus? RelationshipOrMarriageStatus { get; set; }

    /// <summary>
    /// Evaluates cross-field business logic rules during model binding validation.
    /// </summary>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        bool hasWorked = (HadPartTimeJob == true) || (HadFullTimeJob == true);

        // Cannot enter positive years worked if never worked
        if (!hasWorked && NumberOfYearsWorked.HasValue && NumberOfYearsWorked.Value > 0)
        {
            yield return new ValidationResult(
                "You cannot report years worked if you have never had a full-time or part-time job.",
                new[] { nameof(NumberOfYearsWorked) });
        }

        // Years worked cannot exceed age
        if (BirthYear.HasValue && NumberOfYearsWorked.HasValue)
        {
            int calculatedAge = DateTime.UtcNow.Year - BirthYear.Value;
            if (NumberOfYearsWorked.Value > calculatedAge)
            {
                yield return new ValidationResult(
                    "Years worked cannot exceed your age.",
                    new[] { nameof(NumberOfYearsWorked) });
            }
        }

        // Birth order cannot exceed total children (siblings + 1)
        if (BirthOrder.HasValue && NumOfSiblings.HasValue)
        {
            if (BirthOrder.Value > NumOfSiblings.Value + 1)
            {
                yield return new ValidationResult(
                    "Birth order cannot be greater than the total number of children (siblings + 1).",
                    new[] { nameof(BirthOrder) });
            }
        }
    }
}
