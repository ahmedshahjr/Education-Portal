using EducationPortal.Web.AcceptanceTests.Seeding;

namespace EducationPortal.Web.AcceptanceTests.StepDefinitions;

/// <summary>
/// The school a scenario seeds in its Given step. One is registered per scenario, so the step classes of a scenario share it.
/// </summary>
public sealed class SeededSchoolHolder
{
    public SchoolSeeder.SeededSchool? School { get; set; }
}
