using SurveySays.Models.DbModels;

namespace SurveySays.Mappings;

/// <summary>
/// Converts demographic data between the <see cref="Demographic"/> database model
/// and the <see cref="DemographicViewModel"/> used by the demographic pages.
/// </summary>
public static class DemographicMappings
{
    /// <summary>
    /// Creates a view model containing editable values from a database record.
    /// Used when serving the Edit or Details pages.
    /// </summary>
    public static DemographicViewModel ToViewModel(this Demographic demographic)
    {
        return new DemographicViewModel
        {
            BirthYear = demographic.BirthYear,
            Country = demographic.Country,
            HighestEducation = demographic.HighestEducation,
            YourHairColor = demographic.YourHairColor,
            Gender = demographic.Gender,

            // Location
            StateOrProvince = demographic.StateOrProvince,
            CommunityType = demographic.CommunityType,
            NumOfCountriesLivedIn = demographic.NumOfCountriesLivedIn,

            // Personal
            PetPerson = demographic.PetPerson,
            NumOfSiblings = demographic.NumOfSiblings,
            BirthOrder = demographic.BirthOrder,
            MethodOfTransport = demographic.MethodOfTransport,

            // Education & Work
            CurrentStudent = demographic.CurrentStudent,
            FieldOfStudy = demographic.FieldOfStudy,
            HadPartTimeJob = demographic.HadPartTimeJob,
            HadFullTimeJob = demographic.HadFullTimeJob,
            NumberOfYearsWorked = demographic.NumberOfYearsWorked,
            Retired = demographic.Retired,

            // Tech & Characteristics
            UserOS = demographic.UserOS,
            PrimaryPhoneType = demographic.PrimaryPhoneType,
            Gamer = demographic.Gamer,
            Handedness = demographic.Handedness,

            // Optional
            FamilyFinancialsGrowingUp = demographic.FamilyFinancialsGrowingUp,
            RelationshipOrMarriageStatus = demographic.RelationshipOrMarriageStatus
        };
    }

    /// <summary>
    /// Copies user-editable values into an existing database record without changing
    /// its primary key ID or owning ApplicationUserId.
    /// </summary>
    public static void ApplyTo(this DemographicViewModel viewModel, Demographic demographic)
    {
        demographic.BirthYear = viewModel.BirthYear;
        demographic.Country = viewModel.Country.Trim();
        demographic.HighestEducation = viewModel.HighestEducation;
        demographic.YourHairColor = viewModel.YourHairColor;
        demographic.Gender = viewModel.Gender;

        // Location (normalize empty strings to null or trim)
        demographic.StateOrProvince = string.IsNullOrWhiteSpace(viewModel.StateOrProvince) 
            ? null 
            : viewModel.StateOrProvince.Trim();
        demographic.CommunityType = viewModel.CommunityType;
        demographic.NumOfCountriesLivedIn = viewModel.NumOfCountriesLivedIn;

        // Personal
        demographic.PetPerson = viewModel.PetPerson;
        demographic.NumOfSiblings = viewModel.NumOfSiblings;
        demographic.BirthOrder = viewModel.BirthOrder;
        demographic.MethodOfTransport = viewModel.MethodOfTransport;

        // Education & Work
        demographic.CurrentStudent = viewModel.CurrentStudent;
        demographic.FieldOfStudy = string.IsNullOrWhiteSpace(viewModel.FieldOfStudy) 
            ? null 
            : viewModel.FieldOfStudy.Trim();
        demographic.HadPartTimeJob = viewModel.HadPartTimeJob;
        demographic.HadFullTimeJob = viewModel.HadFullTimeJob;
        demographic.NumberOfYearsWorked = viewModel.NumberOfYearsWorked;
        demographic.Retired = viewModel.Retired;

        // Tech & Characteristics
        demographic.UserOS = viewModel.UserOS;
        demographic.PrimaryPhoneType = viewModel.PrimaryPhoneType;
        demographic.Gamer = viewModel.Gamer;
        demographic.Handedness = viewModel.Handedness;

        // Optional
        demographic.FamilyFinancialsGrowingUp = viewModel.FamilyFinancialsGrowingUp;
        demographic.RelationshipOrMarriageStatus = viewModel.RelationshipOrMarriageStatus;
    }

    /// <summary>
    /// Instantiates a new database entity for a user and populates it from the view model.
    /// </summary>
    public static Demographic ToEntity(this DemographicViewModel viewModel, string applicationUserId)
    {
        var demographic = new Demographic
        {
            ApplicationUserId = applicationUserId
        };

        viewModel.ApplyTo(demographic);
        return demographic;
    }
}