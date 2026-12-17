using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Fees.Commands.CreateFeeHead;
using EducationPortal.Application.Fees.Commands.UpdateFeeHead;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Application.Fees.Queries.GetFeeHeads;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Fees;

/// <summary>
/// Fee heads (EDP-39): a code is unique within its school, a fee head is deactivated and never deleted, and another school's
/// fee head is not found (SEC-AUTHZ-03). The Fees module must be on (SEC-AUTHZ-04).
/// </summary>
public class FeeHeadTests : TestBase
{
    [Test]
    public async Task ShouldAddAFeeHeadAndListItWithItsTaxClassification()
    {
        await SetUpSchoolAsync("Fee Heads", "fee-heads.localhost");

        var id = await TestApp.SendAsync<Guid>(new CreateFeeHeadCommand { Code = "lab", Name = "Lab fee", TaxClassification = FeeTaxClassification.ZeroRated });

        var heads = await TestApp.SendAsync<IReadOnlyList<FeeHeadDto>>(new GetFeeHeadsQuery());
        var head = heads.Single(h => h.Id == id);
        head.Code.ShouldBe("LAB");
        head.Name.ShouldBe("Lab fee");
        head.TaxClassification.ShouldBe(FeeTaxClassification.ZeroRated);
        head.IsActive.ShouldBeTrue();
    }

    [Test]
    public async Task ShouldRefuseADuplicateCodeInTheSameSchool()
    {
        await SetUpSchoolAsync("Fee Dupe", "fee-dupe.localhost");
        await TestApp.SendAsync<Guid>(new CreateFeeHeadCommand { Code = "TUITION", Name = "Tuition", TaxClassification = FeeTaxClassification.Exempt });

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(
            new CreateFeeHeadCommand { Code = "tuition", Name = "Tuition again", TaxClassification = FeeTaxClassification.Exempt }));
    }

    [Test]
    public async Task ShouldDeactivateAFeeHeadInsteadOfDeletingIt()
    {
        await SetUpSchoolAsync("Fee Deactivate", "fee-deactivate.localhost");
        var id = await TestApp.SendAsync<Guid>(new CreateFeeHeadCommand { Code = "UNIFORM", Name = "Uniform", TaxClassification = FeeTaxClassification.StandardRated });

        await TestApp.SendAsync(new UpdateFeeHeadCommand { FeeHeadId = id, Name = "Uniform", TaxClassification = FeeTaxClassification.StandardRated, IsActive = false });

        var heads = await TestApp.SendAsync<IReadOnlyList<FeeHeadDto>>(new GetFeeHeadsQuery());
        heads.Single(h => h.Id == id).IsActive.ShouldBeFalse();
    }

    [Test]
    public async Task ShouldNotFindAnotherSchoolsFeeHead()
    {
        var mine = await SetUpSchoolAsync("Fee Mine", "fee-mine.localhost");
        TestApp.UseTenant(mine.Id);
        var other = await SetUpSchoolAsync("Fee Other", "fee-other.localhost");
        TestApp.UseTenant(other.Id);
        var theirs = await TestApp.SendAsync<Guid>(new CreateFeeHeadCommand { Code = "EXAM", Name = "Exam", TaxClassification = FeeTaxClassification.Exempt });

        TestApp.UseTenant(mine.Id);
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(
            new UpdateFeeHeadCommand { FeeHeadId = theirs, Name = "Hijacked", TaxClassification = FeeTaxClassification.Exempt }));
    }

    [Test]
    public async Task ShouldRefuseTheListWhenTheFeesModuleIsOff()
    {
        var school = await TestApp.AddSchoolAsync("Fee Module Off", "fee-module-off.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students]);
        await TestApp.RunAsUserAsync(school.Id, "admin@fee-module-off.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);

        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<IReadOnlyList<FeeHeadDto>>(new GetFeeHeadsQuery()));
    }

    /// <summary>A school with the Students and Fees modules and an administrator.</summary>
    internal static async Task<EntityIds> SetUpSchoolAsync(string name, string domain)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students, ModuleCode.Fees]);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        return school;
    }
}
