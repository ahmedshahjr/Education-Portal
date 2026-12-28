using System.Globalization;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Fees.Commands.AccrueLateFines;
using EducationPortal.Application.Fees.Commands.BillFees;
using EducationPortal.Application.Fees.Commands.CreateFeeHead;
using EducationPortal.Application.Fees.Commands.CreateFeeSchedule;
using EducationPortal.Application.Fees.Commands.DecideFeeConcession;
using EducationPortal.Application.Fees.Commands.ProposeFeeConcession;
using EducationPortal.Application.Fees.Commands.SplitFeeInvoice;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Application.Fees.Queries.GetFeeHeads;
using EducationPortal.Application.Fees.Queries.GetFeeInvoicePdf;
using EducationPortal.Application.Fees.Queries.GetFeeInvoices;
using EducationPortal.Application.Transport.Commands.AddRouteStop;
using EducationPortal.Application.Transport.Commands.AllocateStudentToStop;
using EducationPortal.Application.Transport.Commands.AssignRouteVehicle;
using EducationPortal.Application.Transport.Commands.CreateTransportRoute;
using EducationPortal.Application.Transport.Commands.CreateVehicle;
using EducationPortal.Application.Transport.Commands.EndStudentSeat;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Web.Jobs;
using EducationPortal.Application.Households.Commands.CreateHousehold;
using EducationPortal.Application.Households.Commands.LinkStudentToHousehold;
using EducationPortal.Application.StudentAdmissions.Commands.CreateStudentAdmission;
using EducationPortal.Application.Users.Commands.SetPersonCampuses;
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

/// <summary>
/// Bulk billing, installments and the overdue sweep (EDP-41): one invoice per active student per period, billed again without
/// duplicates; the sibling discount from the second sibling; installments that add up to the total, the first taking the
/// remainder; late fines capped by the schedule. The Fees module must be on (SEC-AUTHZ-04).
/// </summary>
public class BulkBillingTests : TestBase
{
    [Test]
    public async Task ShouldBillEachActiveStudentOfTheGradeOnce()
    {
        var (school, campus) = await SetUpSchoolAsync("Bill Once", "bill-once.localhost");
        await AdmitAsync("Ali", "Khan", "+15555550401", "Class 1", campus);
        await AdmitAsync("Omar", "Ali", "+15555550402", "Class 1", campus);
        await AdmitAsync("Zara", "Noor", "+15555550403", "Class 2", campus);

        var first = await TestApp.SendAsync<BillFeesResult>(new BillFeesCommand { CampusId = campus, AcademicYear = "2026-27", BillingPeriod = "2026-04" });
        var second = await TestApp.SendAsync<BillFeesResult>(new BillFeesCommand { CampusId = campus, AcademicYear = "2026-27", BillingPeriod = "2026-04" });

        first.Created.ShouldBe(2);
        second.Created.ShouldBe(0);
        second.Skipped.ShouldBe(2);
        var invoices = await TestApp.SendAsync<IReadOnlyList<FeeInvoiceDto>>(new GetFeeInvoicesQuery { BillingPeriod = "2026-04" });
        invoices.Count.ShouldBe(2);
        invoices.ShouldAllBe(i => i.Gross == 1000m && i.Discount == 0m && i.Net == 1000m && i.Status == FeeInvoiceStatus.Issued);
        invoices.ShouldAllBe(i => i.DueDate == new DateOnly(2026, 4, 5));
    }

    [Test]
    public async Task ShouldGiveTheSiblingDiscountFromTheSecondSibling()
    {
        var (_, campus) = await SetUpSchoolAsync("Bill Sibling", "bill-sibling.localhost");
        var older = await AdmitAsync("Ali", "Khan", "+15555550410", "Class 1", campus);
        var younger = await AdmitAsync("Sara", "Khan", "+15555550411", "Class 1", campus);
        var household = await TestApp.SendAsync<Guid>(new CreateHouseholdCommand { Code = "HH-BILL1" });
        await TestApp.SendAsync(new LinkStudentToHouseholdCommand { HouseholdId = household, StudentId = older, Reason = "Siblings" });
        await TestApp.SendAsync(new LinkStudentToHouseholdCommand { HouseholdId = household, StudentId = younger, Reason = "Siblings" });

        await TestApp.SendAsync<BillFeesResult>(new BillFeesCommand { CampusId = campus, AcademicYear = "2026-27", BillingPeriod = "2026-05" });

        var invoices = await TestApp.SendAsync<IReadOnlyList<FeeInvoiceDto>>(new GetFeeInvoicesQuery { BillingPeriod = "2026-05" });
        invoices.Count.ShouldBe(2);
        invoices.Count(i => i.Discount == 100m).ShouldBe(1);
        invoices.Count(i => i.Discount == 0m).ShouldBe(1);
        invoices.Single(i => i.Discount == 100m).Net.ShouldBe(900m);
    }

    [Test]
    public async Task ShouldSplitAnInvoiceIntoInstallmentsWithTheRemainderFirst()
    {
        var (school, campus) = await SetUpSchoolAsync("Bill Split", "bill-split.localhost");
        await AdmitAsync("Ali", "Khan", "+15555550420", "Class 1", campus);
        await TestApp.SendAsync<BillFeesResult>(new BillFeesCommand { CampusId = campus, AcademicYear = "2026-27", BillingPeriod = "2026-06" });
        var invoice = (await TestApp.SendAsync<IReadOnlyList<FeeInvoiceDto>>(new GetFeeInvoicesQuery { BillingPeriod = "2026-06" })).Single();

        await TestApp.SendAsync(new SplitFeeInvoiceCommand { InvoiceId = invoice.Id, Count = 3 });

        var parts = await ReadInstallmentsAsync(school.Id, invoice.Id);
        parts.Select(p => p.Amount).ShouldBe([333.34m, 333.33m, 333.33m]);
        parts.Sum(p => p.Amount).ShouldBe(1000m);
        parts[1].DueDate.ShouldBe(new DateOnly(2026, 7, 5));

        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() =>
            TestApp.SendAsync(new SplitFeeInvoiceCommand { InvoiceId = invoice.Id, Count = 2 }));
    }

    [Test]
    public async Task ShouldAccrueACappedLateFineOnAnOverdueInvoice()
    {
        var (_, campus) = await SetUpSchoolAsync("Bill Overdue", "bill-overdue.localhost");
        await AdmitAsync("Ali", "Khan", "+15555550430", "Class 1", campus);
        await TestApp.SendAsync<BillFeesResult>(new BillFeesCommand { CampusId = campus, AcademicYear = "2026-27", BillingPeriod = "2026-04" });

        var swept = await TestApp.SendAsync<int>(new AccrueLateFinesCommand());

        swept.ShouldBe(1);
        var invoice = (await TestApp.SendAsync<IReadOnlyList<FeeInvoiceDto>>(new GetFeeInvoicesQuery { BillingPeriod = "2026-04" })).Single();
        invoice.Status.ShouldBe(FeeInvoiceStatus.Overdue);
        invoice.LateFine.ShouldBe(50m);
        invoice.Balance.ShouldBe(1050m);
    }

    [Test]
    public async Task ShouldApplyAConcessionOnlyToTheFeeHeadsItNames()
    {
        var (school, campus) = await SetUpSchoolAsync("Bill Heads", "bill-heads.localhost");
        var student = await AdmitAsync("Ali", "Khan", "+15555550450", "Class 1", campus);
        var tuition = await FeeHeadIdAsync("TUITION");
        var transport = await AddTransportScheduleAsync(campus);
        var onTuition = await ProposePercentAsync(student, campus, 20m, [tuition]);
        var onTransport = await ProposeAmountAsync(student, campus, 100m, [transport]);
        await ApproveAsync(school, "bill-heads.localhost", onTuition, onTransport);

        await TestApp.SendAsync<BillFeesResult>(new BillFeesCommand { CampusId = campus, AcademicYear = "2026-27", BillingPeriod = "2026-04" });

        var invoice = (await TestApp.SendAsync<IReadOnlyList<FeeInvoiceDto>>(new GetFeeInvoicesQuery { BillingPeriod = "2026-04" })).Single();
        invoice.Gross.ShouldBe(1300m);
        invoice.Discount.ShouldBe(300m);
        invoice.Net.ShouldBe(1000m);
    }

    [Test]
    public async Task ShouldApplyAConcessionThatNamesNoFeeHeadToEveryFeeHead()
    {
        var (school, campus) = await SetUpSchoolAsync("Bill All Heads", "bill-all-heads.localhost");
        var student = await AdmitAsync("Ali", "Khan", "+15555550460", "Class 1", campus);
        await AddTransportScheduleAsync(campus);
        var everything = await ProposePercentAsync(student, campus, 10m, []);
        await ApproveAsync(school, "bill-all-heads.localhost", everything);

        await TestApp.SendAsync<BillFeesResult>(new BillFeesCommand { CampusId = campus, AcademicYear = "2026-27", BillingPeriod = "2026-04" });

        var invoice = (await TestApp.SendAsync<IReadOnlyList<FeeInvoiceDto>>(new GetFeeInvoicesQuery { BillingPeriod = "2026-04" })).Single();
        invoice.Gross.ShouldBe(1300m);
        invoice.Discount.ShouldBe(130m);
        invoice.Net.ShouldBe(1170m);
    }

    [Test]
    public async Task ShouldBillATransportSeatAtItsStopFeeUntilTheSeatEnds()
    {
        var (_, campus) = await SetUpSchoolAsync("Bill Seat", "bill-seat.localhost", ModuleCode.Transport);
        var seated = await AdmitAsync("Ali", "Khan", "+15555550470", "Class 1", campus);
        await AdmitAsync("Sara", "Malik", "+15555550471", "Class 1", campus);
        var vehicle = await TestApp.SendAsync<Guid>(new CreateVehicleCommand
        {
            CampusId = campus,
            PlateNumber = "BUS-SEAT-1",
            SeatCapacity = 2,
            FitnessExpiry = new DateOnly(2027, 6, 30),
            InsuranceExpiry = new DateOnly(2027, 3, 31),
        });
        var route = await TestApp.SendAsync<Guid>(new CreateTransportRouteCommand { CampusId = campus, Name = "Seat loop" });
        var stop = await TestApp.SendAsync<Guid>(new AddRouteStopCommand { RouteId = route, Name = "Main gate", PickupTime = new TimeOnly(7, 10), Sequence = 1, MonthlyFee = 150m });
        await TestApp.SendAsync(new AssignRouteVehicleCommand { RouteId = route, VehicleId = vehicle });
        var seat = await TestApp.SendAsync<Guid>(new AllocateStudentToStopCommand { RouteId = route, StopId = stop, StudentId = seated });

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var period = today.ToString("yyyy-MM", CultureInfo.InvariantCulture);
        var billed = await TestApp.SendAsync<BillFeesResult>(new BillFeesCommand { CampusId = campus, AcademicYear = "2026-27", BillingPeriod = period });

        // Both students get the tuition of the campus; only the seated one also gets the stop's monthly fee on top.
        billed.Created.ShouldBe(2);
        var invoices = await TestApp.SendAsync<IReadOnlyList<FeeInvoiceDto>>(new GetFeeInvoicesQuery { BillingPeriod = period });
        invoices.Count(i => i.Gross == 1150m).ShouldBe(1);
        invoices.Count(i => i.Gross == 1000m).ShouldBe(1);

        // Ending the seat stops the transport charge from the next period on.
        await TestApp.SendAsync(new EndStudentSeatCommand { RouteId = route, AllocationId = seat });
        var nextPeriod = today.AddMonths(1).ToString("yyyy-MM", CultureInfo.InvariantCulture);
        await TestApp.SendAsync<BillFeesResult>(new BillFeesCommand { CampusId = campus, AcademicYear = "2026-27", BillingPeriod = nextPeriod });
        var next = await TestApp.SendAsync<IReadOnlyList<FeeInvoiceDto>>(new GetFeeInvoicesQuery { BillingPeriod = nextPeriod });
        next.Count.ShouldBe(2);
        next.ShouldAllBe(i => i.Gross == 1000m);
    }

    [Test]
    public async Task ShouldRefuseEndingASeatWhenTheTransportModuleIsOff()
    {
        await SetUpSchoolAsync("Seat Module Off", "seat-module-off.localhost");

        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync(
            new EndStudentSeatCommand { RouteId = Guid.NewGuid(), AllocationId = Guid.NewGuid() }));
    }

    private static async Task<Guid> FeeHeadIdAsync(string code) =>
        (await TestApp.SendAsync<IReadOnlyList<FeeHeadDto>>(new GetFeeHeadsQuery())).Single(h => h.Code == code).Id;

    /// <summary>A second fee head, TRANSPORT, with a Class 1 schedule of 300 in the campus for the same year.</summary>
    private static async Task<Guid> AddTransportScheduleAsync(Guid campus)
    {
        var transport = await TestApp.SendAsync<Guid>(new CreateFeeHeadCommand { Code = "TRANSPORT", Name = "Transport", TaxClassification = FeeTaxClassification.ZeroRated });
        await TestApp.SendAsync<Guid>(new CreateFeeScheduleCommand
        {
            CampusId = campus,
            AcademicYear = "2026-27",
            Level = ClassLevel.Class1,
            FeeHeadId = transport,
            Amount = 300m,
            DueDay = 5,
            LateFeePerDay = 2m,
            LateFeeCap = 50m,
            SiblingDiscountPercent = 0m,
        });
        return transport;
    }

    private static async Task<Guid> ProposePercentAsync(Guid student, Guid campus, decimal percent, IReadOnlyList<Guid> feeHeads) =>
        await TestApp.SendAsync<Guid>(new ProposeFeeConcessionCommand
        {
            StudentId = student,
            CampusId = campus,
            Kind = FeeConcessionKind.Merit,
            DiscountType = FeeDiscountType.Percent,
            Value = percent,
            ValidFrom = new DateOnly(2026, 4, 1),
            ValidTo = new DateOnly(2026, 6, 30),
            AcademicYear = "2026-27",
            Reason = "Merit list 2026",
            FeeHeadIds = feeHeads,
        });

    private static async Task<Guid> ProposeAmountAsync(Guid student, Guid campus, decimal amount, IReadOnlyList<Guid> feeHeads) =>
        await TestApp.SendAsync<Guid>(new ProposeFeeConcessionCommand
        {
            StudentId = student,
            CampusId = campus,
            Kind = FeeConcessionKind.Need,
            DiscountType = FeeDiscountType.Amount,
            Value = amount,
            ValidFrom = new DateOnly(2026, 4, 1),
            ValidTo = new DateOnly(2026, 4, 30),
            AcademicYear = "2026-27",
            Reason = "Need assessment",
            FeeHeadIds = feeHeads,
        });

    /// <summary>Approves concessions as another account than their proposer (the proposer cannot decide them).</summary>
    private static async Task ApproveAsync(EntityIds school, string domain, params Guid[] concessions)
    {
        await TestApp.RunAsUserAsync(school.Id, $"principal@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        foreach (var concession in concessions)
        {
            await TestApp.SendAsync(new DecideFeeConcessionCommand { ConcessionId = concession, Decision = FeeConcessionDecision.Approve, Reason = "Approved" });
        }
    }

    [Test]
    public async Task ShouldRefuseBillingWhenTheFeesModuleIsOff()
    {
        var school = await TestApp.AddSchoolAsync("Bill Module Off", "bill-module-off.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students]);
        await TestApp.RunAsUserAsync(school.Id, "admin@bill-module-off.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);

        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<BillFeesResult>(
            new BillFeesCommand { CampusId = Guid.NewGuid(), AcademicYear = "2026-27", BillingPeriod = "2026-04" }));
    }

    [Test]
    public async Task ShouldApplyApprovedConcessionsValidInThePeriodAndSkipPendingOnes()
    {
        var (school, campus) = await SetUpSchoolAsync("Bill Concession", "bill-concession.localhost");
        var student = await AdmitAsync("Ali", "Khan", "+15555550440", "Class 1", campus);
        var percent = await TestApp.SendAsync<Guid>(new ProposeFeeConcessionCommand
        {
            StudentId = student,
            CampusId = campus,
            Kind = FeeConcessionKind.Merit,
            DiscountType = FeeDiscountType.Percent,
            Value = 20m,
            ValidFrom = new DateOnly(2026, 4, 1),
            ValidTo = new DateOnly(2026, 6, 30),
            AcademicYear = "2026-27",
            Reason = "Merit list 2026",
        });
        var amount = await TestApp.SendAsync<Guid>(new ProposeFeeConcessionCommand
        {
            StudentId = student,
            CampusId = campus,
            Kind = FeeConcessionKind.Need,
            DiscountType = FeeDiscountType.Amount,
            Value = 100m,
            ValidFrom = new DateOnly(2026, 4, 1),
            ValidTo = new DateOnly(2026, 4, 30),
            AcademicYear = "2026-27",
            Reason = "Need assessment",
        });
        var expired = await TestApp.SendAsync<Guid>(new ProposeFeeConcessionCommand
        {
            StudentId = student,
            CampusId = campus,
            Kind = FeeConcessionKind.Waiver,
            DiscountType = FeeDiscountType.Percent,
            Value = 50m,
            ValidFrom = new DateOnly(2026, 1, 1),
            ValidTo = new DateOnly(2026, 2, 28),
            AcademicYear = "2026-27",
            Reason = "Winter waiver",
        });
        await TestApp.RunAsUserAsync(school.Id, "principal@bill-concession.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        await TestApp.SendAsync(new DecideFeeConcessionCommand { ConcessionId = percent, Decision = FeeConcessionDecision.Approve, Reason = "Approved" });
        await TestApp.SendAsync(new DecideFeeConcessionCommand { ConcessionId = amount, Decision = FeeConcessionDecision.Approve, Reason = "Approved" });
        await TestApp.SendAsync(new DecideFeeConcessionCommand { ConcessionId = expired, Decision = FeeConcessionDecision.Approve, Reason = "Approved" });

        await TestApp.SendAsync<BillFeesResult>(new BillFeesCommand { CampusId = campus, AcademicYear = "2026-27", BillingPeriod = "2026-04" });

        var invoice = (await TestApp.SendAsync<IReadOnlyList<FeeInvoiceDto>>(new GetFeeInvoicesQuery { BillingPeriod = "2026-04" })).Single();
        invoice.Gross.ShouldBe(1000m);
        invoice.Discount.ShouldBe(300m);
        invoice.Net.ShouldBe(700m);
    }

    /// <summary>A UAE school with the Fees module, a tuition head and a Class 1 schedule (1000, 10% sibling discount, fines 2 a day capped at 50).</summary>
    [Test]
    public async Task ShouldReturnAPdfDocumentForAnInvoice()
    {
        var (_, campus) = await SetUpSchoolAsync("Invoice Pdf", "invoice-pdf.localhost");
        await AdmitAsync("Ali", "Khan", "+15555550530", "Class 1", campus);
        await TestApp.SendAsync<BillFeesResult>(new BillFeesCommand { CampusId = campus, AcademicYear = "2026-27", BillingPeriod = "2026-07" });
        var invoice = (await TestApp.SendAsync<IReadOnlyList<FeeInvoiceDto>>(new GetFeeInvoicesQuery { BillingPeriod = "2026-07" })).Single();

        var (content, fileName) = await TestApp.SendAsync<(byte[] Content, string FileName)>(new GetFeeInvoicePdfQuery { InvoiceId = invoice.Id });

        fileName.ShouldBe($"{invoice.Number}.pdf");
        System.Text.Encoding.ASCII.GetString(content, 0, 5).ShouldBe("%PDF-");
    }

    [Test]
    public async Task ShouldNotFindAPdfForAnInvoiceThatDoesNotExist()
    {
        await SetUpSchoolAsync("Invoice Missing", "invoice-missing.localhost");

        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<(byte[] Content, string FileName)>(new GetFeeInvoicePdfQuery { InvoiceId = Guid.NewGuid() }));
    }

    [Test]
    public async Task ShouldRefuseAPdfToAUserWithoutAccessToTheInvoicesCampus()
    {
        var (school, campus) = await SetUpSchoolAsync("Invoice Pdf Campus", "invoice-pdf-campus.localhost");
        await AdmitAsync("Ali", "Khan", "+15555550531", "Class 1", campus);
        await TestApp.SendAsync<BillFeesResult>(new BillFeesCommand { CampusId = campus, AcademicYear = "2026-27", BillingPeriod = "2026-08" });
        var invoice = (await TestApp.SendAsync<IReadOnlyList<FeeInvoiceDto>>(new GetFeeInvoicesQuery { BillingPeriod = "2026-08" })).Single();

        var userId = await TestApp.RunAsUserAsync(school.Id, "clerk@invoice-pdf-campus.localhost", TestApp.AdministratorPassword, []);
        await GiveFeesViewWithoutCampusAsync(school.Id, userId);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<(byte[] Content, string FileName)>(new GetFeeInvoicePdfQuery { InvoiceId = invoice.Id }));
    }

    /// <summary>Gives the account the Fees View right on every campus, but makes it a person with no campus assigned.</summary>
    private static async Task GiveFeesViewWithoutCampusAsync(int schoolId, string userId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var role = SchoolRole.Create(schoolId, "Fees viewer");
        context.SchoolRoles.Add(role);
        await context.SaveChangesAsync();

        var module = await context.Modules.SingleAsync(m => m.Code == ModuleCode.Fees);
        var campus = await context.Campuses.SingleAsync(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main);
        context.RolePermissions.Add(RolePermission.Create(role, module, campus, allCampuses: true, true, false, false, false, false, false, false));
        context.AccountRoles.Add(AccountRole.Create(schoolId, userId, role.Id));

        var person = UserDetails.Create(schoolId, "Fees", null, "Clerk", UserType.Staff, null);
        context.UserDetails.Add(person);
        await context.SaveChangesAsync();

        var user = await userManager.FindByIdAsync(userId) ?? throw new InvalidOperationException("The account is missing.");
        user.UserDetailsId = person.Id;
        await userManager.UpdateAsync(user);
        await context.SaveChangesAsync();
    }

    [Test]
    public async Task ShouldSweepLateFinesFromTheDailyJobOnceForEachDay()
    {
        var (_, campus) = await SetUpSchoolAsync("Bill Job Sweep", "bill-job-sweep.localhost");
        await AdmitAsync("Ali", "Khan", "+15555550440", "Class 1", campus);
        await TestApp.SendAsync<BillFeesResult>(new BillFeesCommand { CampusId = campus, AcademicYear = "2026-27", BillingPeriod = "2026-04" });
        var runAt = new DateTimeOffset(2026, 4, 10, 0, 15, 0, TimeSpan.Zero);

        await FeeLateFineJob.RunAsMasterAsync(FunctionalTestSetup.SetupScopeFactory, runAt, CancellationToken.None);
        var first = (await TestApp.SendAsync<IReadOnlyList<FeeInvoiceDto>>(new GetFeeInvoicesQuery { BillingPeriod = "2026-04" })).Single();
        await FeeLateFineJob.RunAsMasterAsync(FunctionalTestSetup.SetupScopeFactory, runAt, CancellationToken.None);
        var second = (await TestApp.SendAsync<IReadOnlyList<FeeInvoiceDto>>(new GetFeeInvoicesQuery { BillingPeriod = "2026-04" })).Single();

        first.Status.ShouldBe(FeeInvoiceStatus.Overdue);
        first.LateFine.ShouldBeGreaterThan(0m);
        second.LateFine.ShouldBe(first.LateFine);
        second.Balance.ShouldBe(first.Balance);
    }

    private static async Task<(EntityIds School, Guid Campus)> SetUpSchoolAsync(string name, string domain, params ModuleCode[] extraModules)
    {
        await TestApp.RunAsAdministratorAsync();
        var country = await TestApp.AddCountryAsync("AE", name, ["en"], "en", "Asia/Dubai", "AED");
        var school = await TestApp.AddSchoolAsync(name, domain, country.Id);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students, ModuleCode.Fees, ModuleCode.UsersRoles, .. extraModules]);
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

    /// <summary>Admits a student and places it in the campus, so bulk billing sees it (campus membership is set separately).</summary>
    private static async Task<Guid> AdmitAsync(string firstName, string lastName, string guardianPhone, string classApplied, Guid campus)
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

    private static async Task<List<FeeInstallment>> ReadInstallmentsAsync(int schoolId, Guid invoicePublicId)
    {
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var invoiceId = await context.FeeInvoices.Where(i => i.PublicId == invoicePublicId).Select(i => i.Id).SingleAsync();
        return await context.FeeInstallments.AsNoTracking()
            .Where(f => f.InvoiceId == invoiceId && f.SchoolId == schoolId)
            .OrderBy(f => f.Sequence)
            .ToListAsync();
    }
}
