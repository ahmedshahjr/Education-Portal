using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Parents.Queries.GetMyChildHostel;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Parents;

/// <summary>A parent's view of a linked child's hostel stay (EDP-72), and who is refused.</summary>
public class ParentPortalHostelTests : TestBase
{
    private static readonly ModuleCode[] Modules = [ModuleCode.Students, ModuleCode.AcademicSetup, ModuleCode.Hostel];

    [Test]
    public async Task ShouldShowALinkedChildWithoutABedAndRefuseAnotherChild()
    {
        var setUp = await ParentFixtures.SetUpAsync("Parent Hostel", "parent-hostel.localhost", Modules);
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);

        var stay = await StayAsync(setUp.AliId);

        stay.RoomNumber.ShouldBeNull();
        stay.OutPasses.ShouldBeEmpty();
        await Should.ThrowAsync<ForbiddenAccessException>(() => StayAsync(setUp.ZaraId));
    }

    [Test]
    public async Task ShouldRefuseTheViewWhileTheHostelModuleIsOff()
    {
        var setUp = await ParentFixtures.SetUpAsync("Parent Hostel Off", "parent-hostel-off.localhost");
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);

        await Should.ThrowAsync<ModuleNotEnabledException>(() => StayAsync(setUp.AliId));
    }

    private static Task<MyChildHostelDto> StayAsync(Guid studentId) =>
        TestApp.SendAsync<MyChildHostelDto>(new GetMyChildHostelQuery { StudentId = studentId });
}
