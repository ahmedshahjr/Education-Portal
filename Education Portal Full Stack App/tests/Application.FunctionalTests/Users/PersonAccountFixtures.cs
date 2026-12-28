using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Users;

/// <summary>
/// A school with one person who has a phone and a sign-in account linked to that person. Shared by the sign-in and the
/// password reset tests, so both start from the same account (EDP-51).
/// </summary>
internal static class PersonAccountFixtures
{
    /// <summary>A school with one person who has a phone and a sign-in account linked to that person.</summary>
    public static async Task<EntityIds> SetUpPersonAsync(string name, string? domain, string email, string phone)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students]);
        await TestApp.RunAsUserAsync(school.Id, email, TestApp.AdministratorPassword, [Roles.Administrator]);
        var personId = await AddPersonAsync(school.Id, "Ali", phone);
        await LinkAccountAsync(email, personId);
        return school;
    }

    public static async Task<int> AddPersonAsync(int schoolId, string firstName, string phone)
    {
        TestApp.UseTenant(schoolId);
        var person = UserDetails.Create(schoolId, firstName, null, "Khan", UserType.Teacher, phone);
        await TestApp.AddAsync(person);
        return person.Id;
    }

    public static async Task LinkAccountAsync(string email, int personId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.FindByEmailAsync(email);
        user.ShouldNotBeNull();
        user.UserDetailsId = personId;
        (await userManager.UpdateAsync(user)).Succeeded.ShouldBeTrue();
    }
}
