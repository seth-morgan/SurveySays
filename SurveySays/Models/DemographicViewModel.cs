using System.ComponentModel.DataAnnotations;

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

    [Display(Name = "Agender")]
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

    [Display(Name = "Doctorate")]
    Doctorate,

    [Display(Name = "Professional degree")]
    ProfessionalDegree,

    [Display(Name = "Prefer not to say")]
    PreferNotToSay
}

public enum CommunityType
{
    [Display(Name = "Rural")]
    Rural,

    [Display(Name = "Suburban")]
    Suburban,

    [Display(Name = "Urban")]
    Urban,

    [Display(Name = "Small town")]
    SmallTown,

    [Display(Name = "Other")]
    Other,

    [Display(Name = "Prefer not to say")]
    PreferNotToSay
}

public enum TransportMethod
{
    [Display(Name = "Personal car")]
    Car,

    [Display(Name = "Motorcycle")]
    Motorcycle,

    [Display(Name = "Public transportation")]
    PublicTransit,

    [Display(Name = "Bicycle")]
    Bicycle,

    [Display(Name = "Walking")]
    Walking,

    [Display(Name = "Rideshare")]
    Rideshare,

    [Display(Name = "Taxi")]
    Taxi,

    [Display(Name = "Other")]
    Other,

    [Display(Name = "Prefer not to say")]
    PreferNotToSay
}

public enum OperatingSystem
{
    [Display(Name = "Windows")]
    Windows,

    [Display(Name = "macOS")]
    MacOS,

    [Display(Name = "Linux")]
    Linux,

    [Display(Name = "ChromeOS")]
    ChromeOS,

    [Display(Name = "Android")]
    Android,

    [Display(Name = "iOS")]
    IOS,

    [Display(Name = "Other")]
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

    [Display(Name = "Wealthy")]
    Wealthy,

    [Display(Name = "Prefer not to say")]
    PreferNotToSay
}

public enum RelationshipStatus
{
    [Display(Name = "Single")]
    Single,

    [Display(Name = "Dating")]
    Dating,

    [Display(Name = "In a relationship")]
    InARelationship,

    [Display(Name = "Engaged")]
    Engaged,

    [Display(Name = "Married")]
    Married,

    [Display(Name = "Separated")]
    Separated,

    [Display(Name = "Divorced")]
    Divorced,

    [Display(Name = "Widowed")]
    Widowed,

    [Display(Name = "Prefer not to say")]
    PreferNotToSay
}

public class DemographicViewModel
{
    [Display(Name = "Birth year")]
    public int BirthYear { get; set; }

    [Display(Name = "Country")]
    public string Country { get; set; } = string.Empty;

    [EnumDataType(typeof(Gender))]
    [Display(Name = "Gender")]
    public Gender? Gender { get; set; }

    [EnumDataType(typeof(EducationLevel))]
    [Display(Name = "Highest level of education")]
    public EducationLevel? HighestEducation { get; set; }

    // Current Location and Living
    [Display(Name = "State or province")]
    public string? StateOrProvince { get; set; }

    [EnumDataType(typeof(CommunityType))]
    [Display(Name = "Type of community")]
    public CommunityType? CommunityType { get; set; }

    [Display(Name = "Number of countries lived in")]
    public int? NumOfCountriesLivedIn { get; set; }

    [Display(Name = "Do you consider yourself a pet person?")]
    public bool? PetPerson { get; set; }

    [Display(Name = "Number of siblings")]
    public int? NumOfSiblings { get; set; }

    [Display(Name = "Birth order")]
    public int? BirthOrder { get; set; }

    [EnumDataType(typeof(TransportMethod))]
    [Display(Name = "Primary method of transportation")]
    public TransportMethod? MethodOfTransport { get; set; }

    // Education and Work Experience
    [Display(Name = "Are you currently a student?")]
    public bool? CurrentStudent { get; set; }

    [Display(Name = "Field of study")]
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
    [EnumDataType(typeof(OperatingSystem))]
    [Display(Name = "Primary operating system")]
    public OperatingSystem? UserOS { get; set; }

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
}
