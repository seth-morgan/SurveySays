namespace SurveySays.Models.DbModels;

/// <summary>
/// Defines demographic limits shared by persistence annotations and input
/// validation so that each rule has one authoritative value. Numeric ranges are
/// application validation rules and are not installed as database constraints.
/// </summary>
public static class DemographicConstraints
{
    /// <summary>Minimum accepted length of a country name.</summary>
    public const int CountryMinLength = 2;

    /// <summary>Maximum stored length of a country name.</summary>
    public const int CountryMaxLength = 100;

    /// <summary>Minimum accepted number of countries lived in.</summary>
    public const int CountriesMinAmount = 2;

    /// <summary>Maximum accepted number of countries lived in.</summary>
    public const int CountriesMaxAmount = 100;

    /// <summary>Maximum stored length of a state or province name.</summary>
    public const int StateOrProvinceMaxLength = 100;

    /// <summary>Minimum accepted number of full-time working years.</summary>
    public const int MinimumYearsWorkedFullTime = 0;

    /// <summary>Maximum accepted number of full-time working years.</summary>
    public const int MaximumYearsWorkedFullTime = 80;

    /// <summary>Minimum accepted number of siblings.</summary>
    public const int SiblingsMinAmount = 0;

    /// <summary>Maximum accepted number of siblings.</summary>
    public const int SiblingsMaxAmount = 30;

    /// <summary>Minimum accepted birth order.</summary>
    public const int BirthOrderMin = 1;

    /// <summary>Maximum accepted birth order.</summary>
    public const int BirthOrderMax = 30;
}
