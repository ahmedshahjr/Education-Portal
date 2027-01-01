using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Fees.Commands.BillFees;
using EducationPortal.Application.Fees.Commands.CollectFeePayment;
using EducationPortal.Application.Fees.Commands.ReverseFeeReceipt;
using EducationPortal.Application.Fees.Queries.GetFeeReceipts;
using EducationPortal.Application.Fees.Commands.CreateFeeHead;
using EducationPortal.Application.Fees.Commands.CreateFeeSchedule;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Application.Fees.Queries.GetFeeInvoices;
using EducationPortal.Application.Users.Commands.SetPersonCampuses;
using EducationPortal.Application.StudentAdmissions.Commands.CreateStudentAdmission;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using EducationPortal.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Fees;

/// <summary>Counter collection of fee payments (EDP-42): balance rules, idempotency and the denial cases.</summary>
public class CollectFeePaymentTests : TestBase
{
    [Test]
    public async Task ShouldTakeAPartialPaymentAndLeaveTheInvoicePartiallyPaid()
    {
        var (_, campus) = await SetUpSchoolAsync("Collect Partial", "collect-partial.localhost");
        await AdmitAsync("Ali", "Khan", "+15555550601", "Class 1", campus);
        var invoice = await BillOneInvoiceAsync(campus, "2026-04");

        var receipt = await TestApp.SendAsync<CollectFeePaymentResult>(Payment(invoice.Id, 400m));

        receipt.Number.ShouldStartWith("RCP-");
        var after = await InvoiceAsync(invoice.Id);
        after.Paid.ShouldBe(400m);
        after.Balance.ShouldBe(600m);
        after.Status.ShouldBe(FeeInvoiceStatus.PartiallyPaid);
    }

    [Test]
    public async Task ShouldMarkTheInvoicePaidWhenThePaymentClearsTheBalance()
    {
        var (_, campus) = await SetUpSchoolAsync("Collect Full", "collect-full.localhost");
        await AdmitAsync("Omar", "Ali", "+15555550602", "Class 1", campus);
        var invoice = await BillOneInvoiceAsync(campus, "2026-04");

        await TestApp.SendAsync<CollectFeePaymentResult>(Payment(invoice.Id, 1000m));

        var after = await InvoiceAsync(invoice.Id);
        after.Balance.ShouldBe(0m);
        after.Status.ShouldBe(FeeInvoiceStatus.Paid);
    }

    [Test]
    public async Task ShouldRefuseAPaymentMoreThanTheBalance()
    {
        var (_, campus) = await SetUpSchoolAsync("Collect Over", "collect-over.localhost");
        await AdmitAsync("Zara", "Noor", "+15555550603", "Class 1", campus);
        var invoice = await BillOneInvoiceAsync(campus, "2026-04");

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<CollectFeePaymentResult>(Payment(invoice.Id, 1000.01m)));

        (await InvoiceAsync(invoice.Id)).Balance.ShouldBe(1000m);
    }

    [Test]
    public async Task ShouldRefuseAnAmountWithMoreThanTwoDecimalPlaces()
    {
        var (_, campus) = await SetUpSchoolAsync("Collect Scale", "collect-scale.localhost");
        await AdmitAsync("Sami", "Rafi", "+15555550604", "Class 1", campus);
        var invoice = await BillOneInvoiceAsync(campus, "2026-04");

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<CollectFeePaymentResult>(Payment(invoice.Id, 10.555m)));
    }

    [Test]
    public async Task ShouldReturnTheSameReceiptForARepeatedKeyAndTakeTheMoneyOnce()
    {
        var (_, campus) = await SetUpSchoolAsync("Collect Repeat", "collect-repeat.localhost");
        await AdmitAsync("Lina", "Haq", "+15555550605", "Class 1", campus);
        var invoice = await BillOneInvoiceAsync(campus, "2026-04");
        var key = Guid.NewGuid();

        var first = await TestApp.SendAsync<CollectFeePaymentResult>(Payment(invoice.Id, 250m, key));
        var second = await TestApp.SendAsync<CollectFeePaymentResult>(Payment(invoice.Id, 250m, key));

        second.ReceiptId.ShouldBe(first.ReceiptId);
        second.Number.ShouldBe(first.Number);
        (await InvoiceAsync(invoice.Id)).Paid.ShouldBe(250m);
    }

    [Test]
    public async Task ShouldRefuseACollectionForAUserWithoutAccessToTheInvoicesCampus()
    {
        var (school, campus) = await SetUpSchoolAsync("Collect Denied", "collect-denied.localhost");
        await AdmitAsync("Noor", "Saad", "+15555550606", "Class 1", campus);
        var invoice = await BillOneInvoiceAsync(campus, "2026-04");

        var userId = await TestApp.RunAsUserAsync(school.Id, "clerk@collect-denied.localhost", TestApp.AdministratorPassword, []);
        await GiveFeesCreateWithoutCampusAsync(school.Id, userId);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<CollectFeePaymentResult>(Payment(invoice.Id, 100m)));
    }

    [Test]
    public async Task ShouldRefuseACollectionWhenTheFeesModuleIsOff()
    {
        var school = await TestApp.AddSchoolAsync("Collect Module Off", "collect-module-off.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students]);
        await TestApp.RunAsUserAsync(school.Id, "admin@collect-module-off.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);

        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<CollectFeePaymentResult>(Payment(Guid.NewGuid(), 100m)));
    }

    [Test]
    public async Task ShouldReverseAReceiptAndGiveTheBalanceBack()
    {
        var (school, campus) = await SetUpSchoolAsync("Reverse Back", "reverse-back.localhost");
        await AdmitAsync("Ali", "Khan", "+15555550701", "Class 1", campus);
        var invoice = await BillOneInvoiceAsync(campus, "2026-04");
        var receipt = await TestApp.SendAsync<CollectFeePaymentResult>(Payment(invoice.Id, 400m));

        await TestApp.RunAsUserAsync(school.Id, "approver@reverse-back.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync(new ReverseFeeReceiptCommand { ReceiptId = receipt.ReceiptId, Reason = "Entered against the wrong student" });

        var after = await InvoiceAsync(invoice.Id);
        after.Paid.ShouldBe(0m);
        after.Balance.ShouldBe(1000m);
        after.Status.ShouldBe(FeeInvoiceStatus.Issued);
    }

    [Test]
    public async Task ShouldRefuseTheCollectorReversingTheirOwnReceipt()
    {
        var (_, campus) = await SetUpSchoolAsync("Reverse Own", "reverse-own.localhost");
        await AdmitAsync("Omar", "Ali", "+15555550702", "Class 1", campus);
        var invoice = await BillOneInvoiceAsync(campus, "2026-04");
        var receipt = await TestApp.SendAsync<CollectFeePaymentResult>(Payment(invoice.Id, 400m));

        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync(new ReverseFeeReceiptCommand { ReceiptId = receipt.ReceiptId, Reason = "Changed my mind" }));

        (await InvoiceAsync(invoice.Id)).Paid.ShouldBe(400m);
    }

    [Test]
    public async Task ShouldRefuseASecondReversalOfTheSameReceipt()
    {
        var (school, campus) = await SetUpSchoolAsync("Reverse Twice", "reverse-twice.localhost");
        await AdmitAsync("Zara", "Noor", "+15555550703", "Class 1", campus);
        var invoice = await BillOneInvoiceAsync(campus, "2026-04");
        var receipt = await TestApp.SendAsync<CollectFeePaymentResult>(Payment(invoice.Id, 400m));

        await TestApp.RunAsUserAsync(school.Id, "approver@reverse-twice.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync(new ReverseFeeReceiptCommand { ReceiptId = receipt.ReceiptId, Reason = "First reversal" });

        await Should.ThrowAsync<ValidationException>(() =>
            TestApp.SendAsync(new ReverseFeeReceiptCommand { ReceiptId = receipt.ReceiptId, Reason = "Second reversal" }));

        (await InvoiceAsync(invoice.Id)).Balance.ShouldBe(1000m);
    }

    [Test]
    public void ShouldRefuseAReversalWithoutAReason()
    {
        var validator = new ReverseFeeReceiptCommandValidator();

        validator.Validate(new ReverseFeeReceiptCommand { ReceiptId = Guid.NewGuid(), Reason = "   " }).IsValid.ShouldBeFalse();
        validator.Validate(new ReverseFeeReceiptCommand { ReceiptId = Guid.NewGuid(), Reason = "Wrong student" }).IsValid.ShouldBeTrue();
    }

    [Test]
    public async Task ShouldListReceiptsAndShowWhichWereReversed()
    {
        var (school, campus) = await SetUpSchoolAsync("Receipts List", "receipts-list.localhost");
        await AdmitAsync("Hana", "Iqbal", "+15555550705", "Class 1", campus);
        var invoice = await BillOneInvoiceAsync(campus, "2026-04");
        var first = await TestApp.SendAsync<CollectFeePaymentResult>(Payment(invoice.Id, 300m));
        var second = await TestApp.SendAsync<CollectFeePaymentResult>(Payment(invoice.Id, 200m));

        await TestApp.RunAsUserAsync(school.Id, "approver@receipts-list.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync(new ReverseFeeReceiptCommand { ReceiptId = first.ReceiptId, Reason = "Duplicate entry" });

        var receipts = await TestApp.SendAsync<IReadOnlyList<FeeReceiptDto>>(new GetFeeReceiptsQuery { CampusId = campus });

        receipts.Count.ShouldBe(2);
        receipts.Single(r => r.Id == first.ReceiptId).Reversed.ShouldBeTrue();
        receipts.Single(r => r.Id == second.ReceiptId).Reversed.ShouldBeFalse();
        receipts.Single(r => r.Id == second.ReceiptId).Amount.ShouldBe(200m);
        // The screen shows who collected by user name, never by account id (EDP-42).
        receipts.ShouldAllBe(r => r.CollectedBy != null && r.CollectedBy.Contains('@'));
    }

    [Test]
    public async Task ShouldRefuseAReversalForAnApproverWithoutAccessToTheReceiptsCampus()
    {
        var (school, campus) = await SetUpSchoolAsync("Reverse Denied", "reverse-denied.localhost");
        await AdmitAsync("Sami", "Rafi", "+15555550704", "Class 1", campus);
        var invoice = await BillOneInvoiceAsync(campus, "2026-04");
        var receipt = await TestApp.SendAsync<CollectFeePaymentResult>(Payment(invoice.Id, 400m));

        var userId = await TestApp.RunAsUserAsync(school.Id, "principal@reverse-denied.localhost", TestApp.AdministratorPassword, []);
        await GiveApproveWithoutCampusAsync(school.Id, userId);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync(new ReverseFeeReceiptCommand { ReceiptId = receipt.ReceiptId, Reason = "Not my campus" }));
    }

    internal static async Task GiveApproveWithoutCampusAsync(int schoolId, string userId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var role = SchoolRole.Create(schoolId, "Fees approver");
        context.SchoolRoles.Add(role);
        await context.SaveChangesAsync();

        var module = await context.Modules.SingleAsync(m => m.Code == ModuleCode.Fees);
        var campus = await context.Campuses.SingleAsync(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main);
        context.RolePermissions.Add(RolePermission.Create(role, module, campus, allCampuses: true, canView: true, canCreate: false, canEdit: false, canDelete: false, canApprove: true, canExport: false, canViewHistory: false));
        context.AccountRoles.Add(AccountRole.Create(schoolId, userId, role.Id));

        var person = UserDetails.Create(schoolId, "Principal", null, "Office", UserType.Staff, null);
        context.UserDetails.Add(person);
        await context.SaveChangesAsync();

        var user = await userManager.FindByIdAsync(userId) ?? throw new InvalidOperationException("The account is missing.");
        user.UserDetailsId = person.Id;
        await userManager.UpdateAsync(user);
    }

    internal static CollectFeePaymentCommand Payment(Guid invoiceId, decimal amount, Guid? key = null, DateOnly? receivedOn = null) => new()
    {
        InvoiceId = invoiceId,
        Amount = amount,
        Method = PaymentMethod.Cash,
        ReceivedOn = receivedOn ?? new DateOnly(2026, 4, 10),
        Reference = null,
        IdempotencyKey = key ?? Guid.NewGuid(),
    };

    internal static async Task<FeeInvoiceDto> BillOneInvoiceAsync(Guid campus, string period)
    {
        await TestApp.SendAsync<BillFeesResult>(new BillFeesCommand { CampusId = campus, AcademicYear = "2026-27", BillingPeriod = period });
        var invoices = await TestApp.SendAsync<IReadOnlyList<FeeInvoiceDto>>(new GetFeeInvoicesQuery { BillingPeriod = period });
        return invoices.Single();
    }

    internal static async Task<FeeInvoiceDto> InvoiceAsync(Guid invoiceId)
    {
        var invoices = await TestApp.SendAsync<IReadOnlyList<FeeInvoiceDto>>(new GetFeeInvoicesQuery { BillingPeriod = "2026-04" });
        return invoices.Single(i => i.Id == invoiceId);
    }

    internal static async Task GiveFeesCreateWithoutCampusAsync(int schoolId, string userId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var role = SchoolRole.Create(schoolId, "Fees counter");
        context.SchoolRoles.Add(role);
        await context.SaveChangesAsync();

        var module = await context.Modules.SingleAsync(m => m.Code == ModuleCode.Fees);
        var campus = await context.Campuses.SingleAsync(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main);
        context.RolePermissions.Add(RolePermission.Create(role, module, campus, allCampuses: true, canView: true, canCreate: true, false, false, false, false, false));
        context.AccountRoles.Add(AccountRole.Create(schoolId, userId, role.Id));

        var person = UserDetails.Create(schoolId, "Counter", null, "Clerk", UserType.Staff, null);
        context.UserDetails.Add(person);
        await context.SaveChangesAsync();

        var user = await userManager.FindByIdAsync(userId) ?? throw new InvalidOperationException("The account is missing.");
        user.UserDetailsId = person.Id;
        await userManager.UpdateAsync(user);
    }

    internal static async Task<(EntityIds School, Guid Campus)> SetUpSchoolAsync(
        string name, string domain, string countryCode = "AE", string currencyCode = "AED", string timeZoneId = "Asia/Dubai")
    {
        await TestApp.RunAsAdministratorAsync();
        var country = await TestApp.AddCountryAsync(countryCode, name, ["en"], "en", timeZoneId, currencyCode);
        var school = await TestApp.AddSchoolAsync(name, domain, country.Id);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students, ModuleCode.Fees, ModuleCode.UsersRoles, ModuleCode.Accounting, ModuleCode.OfflineSync]);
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
            SiblingDiscountPercent = 10m,
        });
        return (school, campus);
    }

    internal static async Task<Guid> AdmitAsync(string firstName, string lastName, string guardianPhone, string classApplied, Guid campus)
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

    private static async Task<Guid> CampusOfAsync(int schoolId)
    {
        var campusId = await TestApp.MainCampusIdAsync(schoolId);
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.Id == campusId).Select(c => c.PublicId).SingleAsync();
    }
}
