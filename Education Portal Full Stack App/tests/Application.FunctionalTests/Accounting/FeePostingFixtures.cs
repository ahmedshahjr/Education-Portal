using EducationPortal.Application.Accounting.Commands.EnsureDefaultChartOfAccounts;
using EducationPortal.Application.Accounting.Commands.PostFeePostings;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Fees.Commands.BillFees;
using EducationPortal.Application.Fees.Commands.CreateFeeHead;
using EducationPortal.Application.Fees.Commands.CreateFeeSchedule;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Households.Commands.CreateHousehold;
using EducationPortal.Application.StudentAdmissions.Commands.CreateStudentAdmission;
using EducationPortal.Application.Users.Commands.SetPersonCampuses;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Accounting;

/// <summary>Shared setup for the fee posting tests (EDP-46): a school with the fees and accounting modules, one fee schedule and admitted students.</summary>
public static class FeePostingFixtures
{
    public static readonly DateTimeOffset Now = new(2026, 4, 10, 6, 0, 0, TimeSpan.Zero);

    public static async Task<(EntityIds School, Guid Campus)> SetUpSchoolAsync(string name, string domain)
    {
        await TestApp.RunAsAdministratorAsync();
        var country = await TestApp.AddCountryAsync("AE", name, ["en"], "en", "Asia/Dubai", "AED");
        var school = await TestApp.AddSchoolAsync(name, domain, country.Id);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students, ModuleCode.Fees, ModuleCode.UsersRoles, ModuleCode.Accounting]);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        var campus = await CampusOfAsync(school.Id);
        var head = await TestApp.SendAsync<Guid>(new CreateFeeHeadCommand { Code = "TUITION", Name = "Tuition", TaxClassification = FeeTaxClassification.ZeroRated });
        await TestApp.SendAsync<Guid>(new CreateFeeScheduleCommand
        {
            CampusId = campus,
            AcademicYear = "2026-27",
            Level = ClassLevel.Class1,
            FeeHeadId = head,
            Amount = 1000m,
            DueDay = 5,
            LateFeePerDay = 2m,
            LateFeeCap = 50m,
            SiblingDiscountPercent = 0m,
        });
        return (school, campus);
    }

    public static async Task<Guid> AdmitAsync(string firstName, string lastName, string guardianPhone, string classApplied, Guid campus)
    {
        var student = await TestApp.SendAsync<Guid>(new CreateStudentAdmissionCommand
        {
            FirstName = firstName,
            LastName = lastName,
            DateOfBirth = new DateOnly(2015, 4, 1),
            Gender = Gender.Female,
            FatherName = "Test Father",
            Nationality = "Emirati",
            Address = "1 Test Road",
            City = "Dubai",
            ClassApplied = classApplied,
            GuardianPhone = guardianPhone,
            AdmissionDate = new DateOnly(2026, 3, 1),
        });
        await TestApp.SendAsync(new SetPersonCampusesCommand { PersonId = student, CampusIds = [campus] });
        return student;
    }

    public static async Task<Guid> CampusOfAsync(int schoolId)
    {
        var campusId = await TestApp.MainCampusIdAsync(schoolId);
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.Id == campusId).Select(c => c.PublicId).SingleAsync();
    }

    public static async Task<List<FeePosting>> ReadPostingsAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.FeePostings.AsNoTracking().Where(p => p.SchoolId == schoolId).OrderBy(p => p.Id).ToListAsync();
    }
}
