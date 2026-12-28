using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Fees.Commands.CreateFeeHead;
using EducationPortal.Application.Fees.Commands.CreateFeeSchedule;
using EducationPortal.Application.Fees.Commands.UpdateFeeHead;
using EducationPortal.Application.Fees.Commands.UpdateFeeSchedule;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Application.Fees.Queries.GetFeeSchedules;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using EducationPortal.Domain.Enums;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Fees;

/// <summary>
/// Fee schedules (EDP-39): one per campus, year, grade and fee head; amounts and the due day are range checked; the currency
/// comes from the school's country (PKR, AED...) and never from a constant; an inactive fee head takes no schedule; a
/// school without a country cannot set fees.
/// </summary>
public class FeeScheduleTests : TestBase
{
    [Test]
    public async Task ShouldSetAScheduleAndReadItWithTheCountryCurrency()
    {
        var (school, campus) = await SetUpSchoolWithCountryAsync("Schedule Aed", "schedule-aed.localhost", "AE", "AED");
        var head = await TestApp.SendAsync<Guid>(new CreateFeeHeadCommand { Code = "TUITION", Name = "Tuition", TaxClassification = FeeTaxClassification.ZeroRated });

        await TestApp.SendAsync<Guid>(NewSchedule(campus, head, amount: 1500.50m));

        var rows = await TestApp.SendAsync<IReadOnlyList<FeeScheduleDto>>(new GetFeeSchedulesQuery());
        var row = rows.Single();
        row.Amount.ShouldBe(1500.50m);
        row.CurrencyCode.ShouldBe("AED");
        row.CurrencyDecimals.ShouldBe(2);
        row.FeeHeadCode.ShouldBe("TUITION");
        row.Level.ShouldBe(ClassLevel.Class1);
        row.DueDay.ShouldBe(5);
    }

    [Test]
    public async Task ShouldRefuseASecondScheduleForTheSameGradeYearAndFeeHead()
    {
        var (_, campus) = await SetUpSchoolWithCountryAsync("Schedule Dupe", "schedule-dupe.localhost", "PK", "PKR");
        var head = await TestApp.SendAsync<Guid>(new CreateFeeHeadCommand { Code = "TUITION", Name = "Tuition", TaxClassification = FeeTaxClassification.Exempt });
        await TestApp.SendAsync<Guid>(NewSchedule(campus, head, amount: 100m));

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(NewSchedule(campus, head, amount: 200m)));
    }

    [Test]
    public async Task ShouldRefuseAScheduleForAnInactiveFeeHead()
    {
        var (_, campus) = await SetUpSchoolWithCountryAsync("Schedule Inactive", "schedule-inactive.localhost", "PK", "PKR");
        var head = await TestApp.SendAsync<Guid>(new CreateFeeHeadCommand { Code = "LAB", Name = "Lab", TaxClassification = FeeTaxClassification.Exempt });
        await TestApp.SendAsync(new UpdateFeeHeadCommand { FeeHeadId = head, Name = "Lab", TaxClassification = FeeTaxClassification.Exempt, IsActive = false });

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(NewSchedule(campus, head, amount: 100m)));
    }

    [Test]
    public void ShouldRefuseAnOutOfRangeDueDayAndDiscountInTheValidator()
    {
        var validator = new CreateFeeScheduleCommandValidator();
        var head = Guid.NewGuid();
        var campus = Guid.NewGuid();

        validator.Validate(NewSchedule(campus, head, dueDay: 29)).IsValid.ShouldBeFalse();
        validator.Validate(NewSchedule(campus, head, dueDay: 0)).IsValid.ShouldBeFalse();
        validator.Validate(NewSchedule(campus, head, siblingDiscount: 101m)).IsValid.ShouldBeFalse();
        validator.Validate(NewSchedule(campus, head, amount: -1m)).IsValid.ShouldBeFalse();
        validator.Validate(NewSchedule(campus, head, dueDay: 28, siblingDiscount: 100m)).IsValid.ShouldBeTrue();
    }

    [Test]
    public async Task ShouldRefuseSettingFeesForASchoolWithoutACountry()
    {
        var school = await TestApp.AddSchoolAsync("Schedule No Country", "schedule-no-country.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students, ModuleCode.Fees]);
        await TestApp.RunAsUserAsync(school.Id, "admin@schedule-no-country.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        var campus = await CampusOfAsync(school.Id);
        var head = await TestApp.SendAsync<Guid>(new CreateFeeHeadCommand { Code = "TUITION", Name = "Tuition", TaxClassification = FeeTaxClassification.Exempt });

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(NewSchedule(campus, head, amount: 100m)));
    }

    [Test]
    public async Task ShouldChangeAScheduleAmountWithoutTouchingItsGradeOrYear()
    {
        var (_, campus) = await SetUpSchoolWithCountryAsync("Schedule Change", "schedule-change.localhost", "PK", "PKR");
        var head = await TestApp.SendAsync<Guid>(new CreateFeeHeadCommand { Code = "TUITION", Name = "Tuition", TaxClassification = FeeTaxClassification.Exempt });
        var id = await TestApp.SendAsync<Guid>(NewSchedule(campus, head, amount: 100m));

        await TestApp.SendAsync(new UpdateFeeScheduleCommand { ScheduleId = id, Amount = 250m, DueDay = 10, LateFeePerDay = 5m, LateFeeCap = 100m, SiblingDiscountPercent = 10m });

        var row = (await TestApp.SendAsync<IReadOnlyList<FeeScheduleDto>>(new GetFeeSchedulesQuery())).Single();
        row.Amount.ShouldBe(250m);
        row.DueDay.ShouldBe(10);
        row.Level.ShouldBe(ClassLevel.Class1);
        row.AcademicYear.ShouldBe("2026-27");
    }

    [Test]
    public async Task ShouldRefuseMoreDecimalsThanTheSchoolCurrencyHas()
    {
        var (_, campus) = await SetUpSchoolWithCountryAsync("Schedule Decimals", "schedule-decimals.localhost", "PK", "PKR");
        var head = await TestApp.SendAsync<Guid>(new CreateFeeHeadCommand { Code = "TUITION", Name = "Tuition", TaxClassification = FeeTaxClassification.Exempt });

        (await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(NewSchedule(campus, head, amount: 100.005m))))
            .Errors.ShouldContainKey("Amount");
        var schedule = await TestApp.SendAsync<Guid>(NewSchedule(campus, head, amount: 100.25m));
        (await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new UpdateFeeScheduleCommand { ScheduleId = schedule, Amount = 100m, DueDay = 5, LateFeePerDay = 0.001m })))
            .Errors.ShouldContainKey("LateFeePerDay");
    }

    private static CreateFeeScheduleCommand NewSchedule(Guid campus, Guid head, decimal amount = 100m, int dueDay = 5, decimal siblingDiscount = 0m) => new()
    {
        CampusId = campus,
        AcademicYear = "2026-27",
        Level = ClassLevel.Class1,
        FeeHeadId = head,
        Amount = amount,
        DueDay = dueDay,
        LateFeePerDay = 2m,
        LateFeeCap = 50m,
        SiblingDiscountPercent = siblingDiscount,
    };

    private static async Task<Guid> CampusOfAsync(int schoolId)
    {
        var campusId = await TestApp.MainCampusIdAsync(schoolId);

        // The test helper runs as the master tenant, so the school's own campus filter does not hide the row.
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.Id == campusId).Select(c => c.PublicId).SingleAsync();
    }

    private static async Task<(EntityIds School, Guid Campus)> SetUpSchoolWithCountryAsync(string name, string domain, string countryCode, string currency)
    {
        await TestApp.RunAsAdministratorAsync();
        var country = await TestApp.AddCountryAsync(countryCode, name, ["en"], "en", "Asia/Dubai", currency);
        var school = await TestApp.AddSchoolAsync(name, domain, country.Id);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students, ModuleCode.Fees]);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [EducationPortal.Domain.Constants.Roles.Administrator]);
        return (school, await CampusOfAsync(school.Id));
    }
}
