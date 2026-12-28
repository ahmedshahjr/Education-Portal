using EducationPortal.Domain.Enums;
using static EducationPortal.Application.FunctionalTests.Communication.CommunicationTestHelpers;

namespace EducationPortal.Application.FunctionalTests.Communication;

/// <summary>
/// The audience of a broadcast can be narrowed to a campus, a class level, a section or a school role (EDP-48). The recipient
/// count shows the narrowing before anything is sent. A campus of another school is never reached.
/// </summary>
public class BroadcastAudienceTests : TestBase
{
    [Test]
    public async Task ShouldNarrowTheRecipientCountToTheChosenCampus()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students, ModuleCode.ParentCommunication]);
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        var campusId = await AddCampusAsync(school.Id, "North campus", "0002");
        var campus = await PublicIdAsync(school.Id, campusId);

        // The administrator has no person record on the campus, so the campus audience reaches nobody.
        (await GetJsonAsync(admin, "/api/Broadcasts/recipient-count?audience=All")).GetInt32().ShouldBe(1);
        (await GetJsonAsync(admin, $"/api/Broadcasts/recipient-count?audience=All&campusId={campus}")).GetInt32().ShouldBe(0);
    }
}
