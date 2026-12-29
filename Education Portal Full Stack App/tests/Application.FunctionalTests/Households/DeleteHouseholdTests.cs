using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Households.Commands.CreateHousehold;
using EducationPortal.Application.Households.Commands.DeleteHousehold;
using EducationPortal.Application.Households.Commands.LinkStudentToHousehold;
using EducationPortal.Application.Households.Queries.GetHouseholds;
using EducationPortal.Application.Households.Dtos;
using EducationPortal.Application.StudentAdmissions.Commands.CreateStudentAdmission;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Households;

/// <summary>
/// Deleting a household (EDP-31): only an empty one, only of the school, only with the Students module and Delete right.
/// </summary>
public class DeleteHouseholdTests : TestBase
{
    [Test]
    public async Task ShouldDeleteAnEmptyHousehold()
    {
        var school = await SetUpSchoolAsync("Delete One", "delete-one.localhost");
        TestApp.UseTenant(school.Id);
        var household = await TestApp.SendAsync<Guid>(new CreateHouseholdCommand { Code = "HH-D1" });

        await TestApp.SendAsync(new DeleteHouseholdCommand(household));

        var listed = await TestApp.SendAsync<IReadOnlyList<HouseholdListItemDto>>(new GetHouseholdsQuery());
        listed.ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldRefuseAHouseholdWithAStudent()
    {
        var school = await SetUpSchoolAsync("Delete Full", "delete-full.localhost");
        TestApp.UseTenant(school.Id);
        var student = await AdmitAsync("Ali", "Khan");
        var household = await TestApp.SendAsync<Guid>(new CreateHouseholdCommand { Code = "HH-D2" });
        await TestApp.SendAsync(new LinkStudentToHouseholdCommand { HouseholdId = household, StudentId = student, Reason = "Siblings" });

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new DeleteHouseholdCommand(household)));
    }

    [Test]
    public async Task ShouldNotFindAnotherSchoolsHousehold()
    {
        var mine = await SetUpSchoolAsync("Delete Mine", "delete-mine.localhost");
        var theirs = await SetUpSchoolAsync("Delete Theirs", "delete-theirs.localhost");
        TestApp.UseTenant(theirs.Id);
        var otherHousehold = await TestApp.SendAsync<Guid>(new CreateHouseholdCommand { Code = "HH-D3" });
        TestApp.UseTenant(mine.Id);
        await TestApp.RunAsUserAsync(mine.Id, "again@delete-mine.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);

        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(new DeleteHouseholdCommand(otherHousehold)));
    }

    [Test]
    public async Task ShouldRefuseAUserWithoutTheDeleteRight()
    {
        var school = await SetUpSchoolAsync("Delete Right", "delete-right.localhost");
        TestApp.UseTenant(school.Id);
        var household = await TestApp.SendAsync<Guid>(new CreateHouseholdCommand { Code = "HH-D4" });
        await TestApp.RunAsUserAsync(school.Id, "nobody@delete-right.localhost", TestApp.AdministratorPassword, []);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new DeleteHouseholdCommand(household)));
    }

    [Test]
    public async Task ShouldRefuseWhenTheStudentsModuleIsOff()
    {
        var school = await TestApp.AddSchoolAsync("Delete Module", "delete-module.localhost");
        await TestApp.RunAsUserAsync(school.Id, "admin@delete-module.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        await SwitchModuleAsync(ModuleCode.Students, active: false);
        TestApp.UseTenant(school.Id);

        var refused = await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync(new DeleteHouseholdCommand(Guid.NewGuid())));

        refused.ModuleCode.ShouldBe(ModuleCode.Students);
    }

    private static async Task SwitchModuleAsync(ModuleCode code, bool active)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var module = await context.Modules.SingleAsync(m => m.Code == code);
        if (active) module.Activate(); else module.Deactivate();
        await context.SaveChangesAsync();
    }

    private static async Task<Guid> AdmitAsync(string firstName, string lastName) =>
        await TestApp.SendAsync<Guid>(new CreateStudentAdmissionCommand
        {
            FirstName = firstName,
            LastName = lastName,
            DateOfBirth = new DateOnly(2015, 4, 1),
            Gender = Gender.Female,
            FatherName = "Test Father",
            Nationality = "Pakistani",
            Address = "1 Test Road",
            City = "Lahore",
            ClassApplied = "Class 1",
            GuardianPhone = "+15555550100",
            AdmissionDate = DateOnly.FromDateTime(DateTime.UtcNow),
        });

    /// <summary>A school with the Students module and an administrator. The modules are switched on for this school only.</summary>
    private static async Task<EntityIds> SetUpSchoolAsync(string name, string domain)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students]);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        return school;
    }
}
