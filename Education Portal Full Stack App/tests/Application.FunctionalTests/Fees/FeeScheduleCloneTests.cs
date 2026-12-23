using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Fees.Commands.CloneFeeSchedules;
using EducationPortal.Application.Fees.Commands.CreateFeeHead;
using EducationPortal.Application.Fees.Commands.CreateFeeSchedule;
using EducationPortal.Application.Fees.Commands.UpdateFeeHead;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Application.Fees.Queries.GetFeeSchedules;
using EducationPortal.Domain.Enums;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Fees;

/// <summary>
/// Clone to Next Year (EDP-39): the schedules of one campus are copied to the next academic year; a schedule that already
/// exists in the new year is kept as it is; an inactive fee head is skipped; the two years must differ.
/// </summary>
public class FeeScheduleCloneTests : TestBase
{
    [Test]
    public async Task ShouldCopyEachScheduleToTheNextYearAndKeepTheOneAlreadyThere()
    {
        var (_, campus) = await SetUpSchoolAsync("Clone Copy", "clone-copy.localhost");
        var tuition = await TestApp.SendAsync<Guid>(new CreateFeeHeadCommand { Code = "TUITION", Name = "Tuition", TaxClassification = FeeTaxClassification.Exempt });
        var lab = await TestApp.SendAsync<Guid>(new CreateFeeHeadCommand { Code = "LAB", Name = "Lab", TaxClassification = FeeTaxClassification.Exempt });
        await TestApp.SendAsync<Guid>(NewSchedule(campus, tuition, "2026-27", amount: 100m));
        await TestApp.SendAsync<Guid>(NewSchedule(campus, lab, "2026-27", amount: 40m));
        await TestApp.SendAsync<Guid>(NewSchedule(campus, tuition, "2027-28", amount: 999m));

        var created = await TestApp.SendAsync<int>(new CloneFeeSchedulesCommand { CampusId = campus, FromAcademicYear = "2026-27", ToAcademicYear = "2027-28" });

        created.ShouldBe(1);
        var next = (await TestApp.SendAsync<IReadOnlyList<FeeScheduleDto>>(new GetFeeSchedulesQuery { CampusId = campus, AcademicYear = "2027-28" })).ToList();
        next.Count.ShouldBe(2);
        next.Single(r => r.FeeHeadCode == "TUITION").Amount.ShouldBe(999m);
        next.Single(r => r.FeeHeadCode == "LAB").Amount.ShouldBe(40m);
    }

    [Test]
    public async Task ShouldSkipAnInactiveFeeHead()
    {
        var (_, campus) = await SetUpSchoolAsync("Clone Inactive", "clone-inactive.localhost");
        var tuition = await TestApp.SendAsync<Guid>(new CreateFeeHeadCommand { Code = "TUITION", Name = "Tuition", TaxClassification = FeeTaxClassification.Exempt });
        var lab = await TestApp.SendAsync<Guid>(new CreateFeeHeadCommand { Code = "LAB", Name = "Lab", TaxClassification = FeeTaxClassification.Exempt });
        await TestApp.SendAsync<Guid>(NewSchedule(campus, tuition, "2026-27", amount: 100m));
        await TestApp.SendAsync<Guid>(NewSchedule(campus, lab, "2026-27", amount: 40m));
        await TestApp.SendAsync(new UpdateFeeHeadCommand { FeeHeadId = lab, Name = "Lab", TaxClassification = FeeTaxClassification.Exempt, IsActive = false });

        var created = await TestApp.SendAsync<int>(new CloneFeeSchedulesCommand { CampusId = campus, FromAcademicYear = "2026-27", ToAcademicYear = "2027-28" });

        created.ShouldBe(1);
        var next = await TestApp.SendAsync<IReadOnlyList<FeeScheduleDto>>(new GetFeeSchedulesQuery { CampusId = campus, AcademicYear = "2027-28" });
        next.Single().FeeHeadCode.ShouldBe("TUITION");
    }

    [Test]
    public void ShouldRefuseTheSameYearInTheValidator()
    {
        var validator = new CloneFeeSchedulesCommandValidator();
        var campus = Guid.NewGuid();

        validator.Validate(new CloneFeeSchedulesCommand { CampusId = campus, FromAcademicYear = "2026-27", ToAcademicYear = "2026-27" }).IsValid.ShouldBeFalse();
        validator.Validate(new CloneFeeSchedulesCommand { CampusId = campus, FromAcademicYear = "2026-27", ToAcademicYear = "" }).IsValid.ShouldBeFalse();
        validator.Validate(new CloneFeeSchedulesCommand { CampusId = campus, FromAcademicYear = "2026-27", ToAcademicYear = "2027-28" }).IsValid.ShouldBeTrue();
    }

    private static CreateFeeScheduleCommand NewSchedule(Guid campus, Guid head, string year, decimal amount) => new()
    {
        CampusId = campus,
        AcademicYear = year,
        Level = ClassLevel.Class1,
        FeeHeadId = head,
        Amount = amount,
        DueDay = 5,
        LateFeePerDay = 2m,
        LateFeeCap = 50m,
        SiblingDiscountPercent = 0m,
    };

    private static async Task<(EntityIds School, Guid Campus)> SetUpSchoolAsync(string name, string domain)
    {
        await TestApp.RunAsAdministratorAsync();
        var country = await TestApp.AddCountryAsync("PK", name, ["en"], "en", "Asia/Karachi", "PKR");
        var school = await TestApp.AddSchoolAsync(name, domain, country.Id);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students, ModuleCode.Fees]);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [EducationPortal.Domain.Constants.Roles.Administrator]);
        return (school, await TestApp.MainCampusPublicIdAsync(school.Id));
    }
}
