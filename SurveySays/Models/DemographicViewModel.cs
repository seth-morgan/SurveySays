using System.ComponentModel.DataAnnotations;

public class DemographicViewModel
{
    [Required]
    public int BirthYear { get; set; }
    [Required]
    public string Country { get; set; }
    [Required]
    public string HighestEducation { get; set; }
    // Current Location and Living
    public string? StateOrProvince { get; set; }
    public string? Community { get; set; }
    public int? NumOfCountriesLivedIn { get; set; }
    public bool? PetPerson { get; set; }
    public int? NumOfSiblings { get; set; }
    public int? BirthOrder { get; set; } // first born?
    public string? MethodOfTransport { get; set; }
    // Education and Work Experience
    public bool? CurrentStudent { get; set; }
    public string? FieldOfStudy { get; set; }
    public bool? HadPartTimeJob { get; set; }
    public bool? HadFullTimeJob { get; set; }
    public int? NumberOfYearsWorked { get; set; }
    public bool? Retired { get; set; }
    // Technology and Personal Characteristics
    public string? UserOS { get; set; }
    public string? PrimaryPhoneType { get; set; }
    public bool? Gamer { get; set; }
    public bool? Handedness { get; set; }
}