using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Transport.Commands.EndStudentSeat;
using EducationPortal.Application.Transport.Commands.RecordBoarding;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Transport;

/// <summary>The denial cases of logging a boarding (EDP-71): the module must be on, and the user must hold the Create right.</summary>
public class TransportBoardingDenialTests : TestBase
{
    [Test]
    public async Task ShouldRefuseLoggingABoardingWhenTheTransportModuleIsOff()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("Boarding Module Off", "boarding-module-off.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.UsersRoles]);
        await TestApp.RunAsUserAsync(school.Id, "admin@boarding-module-off.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);

        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync(
            new RecordBoardingCommand { RouteId = Guid.NewGuid(), AllocationId = Guid.NewGuid(), Kind = BoardingKind.Boarded }));
    }

    [Test]
    public async Task ShouldRefuseLoggingABoardingForAUserWithoutTheCreateRight()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("Boarding No Right", "boarding-no-right.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Transport, ModuleCode.UsersRoles]);
        await TestApp.RunAsUserAsync(school.Id, "reader@boarding-no-right.localhost", TestApp.AdministratorPassword, []);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(
            new RecordBoardingCommand { RouteId = Guid.NewGuid(), AllocationId = Guid.NewGuid(), Kind = BoardingKind.Boarded }));
    }

    [Test]
    public async Task ShouldRefuseEndingASeatForAUserWithoutTheDeleteRight()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("Seat No Right", "seat-no-right.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Transport, ModuleCode.UsersRoles]);
        await TestApp.RunAsUserAsync(school.Id, "reader@seat-no-right.localhost", TestApp.AdministratorPassword, []);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(
            new EndStudentSeatCommand { RouteId = Guid.NewGuid(), AllocationId = Guid.NewGuid() }));
    }
}
