using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Parents.Queries.GetMyChildTransport;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Parents;

/// <summary>A parent's view of a linked child's school transport (EDP-71), and who is refused.</summary>
public class ParentPortalTransportTests : TestBase
{
    private static readonly ModuleCode[] Modules = [ModuleCode.Students, ModuleCode.AcademicSetup, ModuleCode.Transport];

    [Test]
    public async Task ShouldShowTheLinkedChildsRouteStopAndPickupTimeAndRefuseAnotherChild()
    {
        var setUp = await ParentFixtures.SetUpAsync("Parent Transport", "parent-transport.localhost", Modules);
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        (await SeatsAsync(setUp.AliId)).ShouldBeEmpty();

        await SeatAsync(setUp);

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        var seat = (await SeatsAsync(setUp.AliId)).Single();
        seat.ShouldBe(new MyChildTransportDto("North line", "Model Town", new TimeOnly(7, 30), null, null));
        await Should.ThrowAsync<ForbiddenAccessException>(() => SeatsAsync(setUp.ZaraId));
    }

    [Test]
    public async Task ShouldRefuseTheViewWhileTheTransportModuleIsOff()
    {
        var setUp = await ParentFixtures.SetUpAsync("Parent Transport Off", "parent-transport-off.localhost");
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);

        await Should.ThrowAsync<ModuleNotEnabledException>(() => SeatsAsync(setUp.AliId));
    }

    private static Task<IReadOnlyList<MyChildTransportDto>> SeatsAsync(Guid studentId) =>
        TestApp.SendAsync<IReadOnlyList<MyChildTransportDto>>(new GetMyChildTransportQuery { StudentId = studentId });

    private static async Task SeatAsync(ParentSetup setUp)
    {
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.SubmitterId, [Roles.Administrator]);
        var campusId = await TestApp.MainCampusIdAsync(setUp.School.Id);
        var route = TransportRoute.Create(setUp.School.Id, campusId, "North line");
        await TestApp.AddAsync(route);
        var stop = RouteStop.Create(setUp.School.Id, campusId, route.Id, "Model Town", new TimeOnly(7, 30), 1);
        await TestApp.AddAsync(stop);
        await TestApp.AddAsync(StudentTransportAllocation.Create(setUp.School.Id, campusId, await PersonIdAsync(setUp.AliId), route.Id, stop.Id, new DateOnly(2026, 9, 1)));
    }

    private static async Task<int> PersonIdAsync(Guid publicId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.UserDetails.Where(u => u.PublicId == publicId).Select(u => u.Id).SingleAsync();
    }
}
