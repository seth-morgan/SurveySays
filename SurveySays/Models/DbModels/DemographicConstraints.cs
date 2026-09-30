namespace SurveySays.Models.DbModels;

/// <summary>
/// Defines demographic limits shared by persistence annotations and input
/// validation so that each rule has one authoritative value. Numeric ranges are
/// application validation rules and are not installed as database constraints.
/// </summary>
public static class DemographicConstraints
{
    public const int CountryMinLength = 2;

    public const int CountryMaxLength = 100;

    public const int CountriesMinAmount = 2;

    public const int CountriesMaxAmount = 100;

    public const int StateOrProvinceMaxLength = 100;

    public const int MinimumYearsWorkedFullTime = 0;

    public const int MaximumYearsWorkedFullTime = 80;

    public const int SiblingsMinAmount = 0;

    public const int SiblingsMaxAmount = 30;

    public const int BirthOrderMin = 1;

    public const int BirthOrderMax = 30;
}
