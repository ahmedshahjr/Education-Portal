using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.HrPayroll.Commands.DecideEmployeeLoan;
using EducationPortal.Application.HrPayroll.Commands.RequestEmployeeLoan;
using EducationPortal.Application.HrPayroll.Common;
using EducationPortal.Application.HrPayroll.Queries.GetEmployeeLoans;
using EducationPortal.Application.Users.Commands.CreateUserDetails;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.HrPayroll;

/// <summary>
/// Employee loans (EDP-58): a request, a second person's decision, and the remainder-first instalment schedule. Each use
/// case is tested for the valid case, the rejected cases and the denial cases (another school, a campus the user is not
/// assigned to, the HR and payroll module off).
/// </summary>
public class EmployeeLoanTests : TestBase
{
    private static readonly DateOnly StartMonth = new(2027, 2, 15);

    [Test]
    public async Task ShouldCreateAnInstalmentScheduleThatAddsUpToThePrincipalWithTheRemainderFirst()
    {
        var school = await SetUpSchoolAsync("Loan Schedule", "loan-schedule.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var teacher = await AddStaffAsync(school.Id, "Hina", "Teacher");

        TestApp.UseTenant(school.Id);
        var loan = await TestApp.SendAsync<Guid>(new RequestEmployeeLoanCommand
        {
            StaffId = teacher,
            CampusId = campus,
            Principal = 1000m,
            InstallmentCount = 3,
            StartRecoveryMonth = StartMonth,
            Reason = "Advance for a family emergency.",
        });

        await RunAsSecondApproverAsync(school.Id, "loan-schedule.localhost");
        await TestApp.SendAsync(new DecideEmployeeLoanCommand { LoanId = loan, Approve = true });

        var row = (await TestApp.SendAsync<IReadOnlyList<EmployeeLoanDto>>(new GetEmployeeLoansQuery { CampusId = campus })).ShouldHaveSingleItem();
        row.Status.ShouldBe(EmployeeLoanStatus.Active);
        row.StaffName.ShouldBe("Hina Teacher");
        row.Principal.ShouldBe(1000m);
        row.RemainingBalance.ShouldBe(1000m);
        row.Installments.Select(i => i.Amount).ShouldBe([333.34m, 333.33m, 333.33m]);
        row.Installments.Sum(i => i.Amount).ShouldBe(1000m);
        row.Installments.Select(i => i.DueMonth).ShouldBe([new DateOnly(2027, 2, 1), new DateOnly(2027, 3, 1), new DateOnly(2027, 4, 1)]);
        row.Installments.Any(i => i.IsRecovered).ShouldBeFalse();
    }

    [Test]
    public async Task ShouldNotCreateInstalmentsUntilASecondPersonApproves()
    {
        var school = await SetUpSchoolAsync("Loan Pending", "loan-pending.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var teacher = await AddStaffAsync(school.Id, "Bilal", "Teacher");

        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<Guid>(new RequestEmployeeLoanCommand { StaffId = teacher, CampusId = campus, Principal = 500m, InstallmentCount = 5, StartRecoveryMonth = StartMonth, Reason = "Car repair." });

        var row = (await TestApp.SendAsync<IReadOnlyList<EmployeeLoanDto>>(new GetEmployeeLoansQuery { CampusId = campus })).ShouldHaveSingleItem();
        row.Status.ShouldBe(EmployeeLoanStatus.Pending);
        row.Installments.ShouldBeEmpty();
        row.RemainingBalance.ShouldBe(500m);
    }

    [Test]
    public async Task ShouldRefuseADecisionByThePersonWhoRequestedTheLoan()
    {
        var school = await SetUpSchoolAsync("Loan Self", "loan-self.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var teacher = await AddStaffAsync(school.Id, "Zara", "Teacher");

        TestApp.UseTenant(school.Id);
        var loan = await TestApp.SendAsync<Guid>(new RequestEmployeeLoanCommand { StaffId = teacher, CampusId = campus, Principal = 200m, InstallmentCount = 2, StartRecoveryMonth = StartMonth, Reason = "Books." });

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new DecideEmployeeLoanCommand { LoanId = loan, Approve = true }));
    }

    [Test]
    public async Task ShouldRefuseADecisionByAUserWhoLacksTheApproveRight()
    {
        var school = await SetUpSchoolAsync("Loan No Approve", "loan-no-approve.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var teacher = await AddStaffAsync(school.Id, "Lubna", "Teacher");

        TestApp.UseTenant(school.Id);
        var loan = await TestApp.SendAsync<Guid>(new RequestEmployeeLoanCommand { StaffId = teacher, CampusId = campus, Principal = 600m, InstallmentCount = 3, StartRecoveryMonth = StartMonth, Reason = "Medical bills." });

        var viewerId = await TestApp.RunAsUserAsync(school.Id, "viewer@loan-no-approve.localhost", TestApp.AdministratorPassword, []);
        await GiveViewWithoutApproveAsync(school.Id, viewerId);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new DecideEmployeeLoanCommand { LoanId = loan, Approve = true }));
    }

    [Test]
    public async Task ShouldRecordASecurityAuditEventWhenALoanIsDecided()
    {
        var school = await SetUpSchoolAsync("Loan Audit", "loan-audit.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var teacher = await AddStaffAsync(school.Id, "Rabia", "Teacher");

        TestApp.UseTenant(school.Id);
        var loan = await TestApp.SendAsync<Guid>(new RequestEmployeeLoanCommand { StaffId = teacher, CampusId = campus, Principal = 800m, InstallmentCount = 4, StartRecoveryMonth = StartMonth, Reason = "Rent deposit." });

        await RunAsSecondApproverAsync(school.Id, "loan-audit.localhost");
        await TestApp.SendAsync(new DecideEmployeeLoanCommand { LoanId = loan, Approve = true });

        var entry = await AuditEventAsync(SecurityAuditEventType.EmployeeLoanDecided, loan);
        entry.TargetType.ShouldBe(nameof(EmployeeLoan));
        entry.Outcome.ShouldBe(SecurityAuditOutcome.Success);
    }

    [Test]
    public async Task ShouldRefuseALoanDecisionWithoutASignIn()
    {
        var school = await SetUpSchoolAsync("Loan Anonymous", "loan-anonymous.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var teacher = await AddStaffAsync(school.Id, "Tariq", "Teacher");

        TestApp.UseTenant(school.Id);
        var loan = await TestApp.SendAsync<Guid>(new RequestEmployeeLoanCommand { StaffId = teacher, CampusId = campus, Principal = 150m, InstallmentCount = 1, StartRecoveryMonth = StartMonth, Reason = "Books." });

        TestApp.SignOut();
        await Should.ThrowAsync<UnauthorizedAccessException>(() => TestApp.SendAsync(new DecideEmployeeLoanCommand { LoanId = loan, Approve = true }));
    }

    [Test]
    public async Task ShouldRejectALoanWithoutCreatingInstalments()
    {
        var school = await SetUpSchoolAsync("Loan Reject", "loan-reject.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var teacher = await AddStaffAsync(school.Id, "Kamal", "Teacher");

        TestApp.UseTenant(school.Id);
        var loan = await TestApp.SendAsync<Guid>(new RequestEmployeeLoanCommand { StaffId = teacher, CampusId = campus, Principal = 300m, InstallmentCount = 3, StartRecoveryMonth = StartMonth, Reason = "Rent." });

        await RunAsSecondApproverAsync(school.Id, "loan-reject.localhost");
        await TestApp.SendAsync(new DecideEmployeeLoanCommand { LoanId = loan, Approve = false });

        var row = (await TestApp.SendAsync<IReadOnlyList<EmployeeLoanDto>>(new GetEmployeeLoansQuery { CampusId = campus })).ShouldHaveSingleItem();
        row.Status.ShouldBe(EmployeeLoanStatus.Rejected);
        row.Installments.ShouldBeEmpty();
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new DecideEmployeeLoanCommand { LoanId = loan, Approve = true }));
    }

    [Test]
    public async Task ShouldRefuseASecondOpenLoanForTheSameStaffMember()
    {
        var school = await SetUpSchoolAsync("Loan Open", "loan-open.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var teacher = await AddStaffAsync(school.Id, "Sara", "Teacher");

        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<Guid>(new RequestEmployeeLoanCommand { StaffId = teacher, CampusId = campus, Principal = 400m, InstallmentCount = 4, StartRecoveryMonth = StartMonth, Reason = "Travel." });

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(new RequestEmployeeLoanCommand { StaffId = teacher, CampusId = campus, Principal = 100m, InstallmentCount = 1, StartRecoveryMonth = StartMonth, Reason = "Another." }));
    }

    [Test]
    public async Task ShouldRefuseAPrincipalTooSmallForItsInstalments()
    {
        var school = await SetUpSchoolAsync("Loan Small", "loan-small.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var teacher = await AddStaffAsync(school.Id, "Yusuf", "Teacher");

        TestApp.UseTenant(school.Id);
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(new RequestEmployeeLoanCommand { StaffId = teacher, CampusId = campus, Principal = 0.05m, InstallmentCount = 10, StartRecoveryMonth = StartMonth, Reason = "Tiny." }));
    }

    [Test]
    public async Task ShouldRefuseAnInstalmentCountOutsideTheAllowedRange()
    {
        var school = await SetUpSchoolAsync("Loan Count", "loan-count.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var teacher = await AddStaffAsync(school.Id, "Nadia", "Teacher");

        TestApp.UseTenant(school.Id);
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(new RequestEmployeeLoanCommand { StaffId = teacher, CampusId = campus, Principal = 100m, InstallmentCount = 0, StartRecoveryMonth = StartMonth, Reason = "Zero." }));
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(new RequestEmployeeLoanCommand { StaffId = teacher, CampusId = campus, Principal = 100m, InstallmentCount = 121, StartRecoveryMonth = StartMonth, Reason = "Too many." }));
    }

    [Test]
    public async Task ShouldNotShowOrDecideAnotherSchoolsLoan()
    {
        var one = await SetUpSchoolAsync("Loan Isolation One", "loan-iso-one.localhost");
        var two = await SetUpSchoolAsync("Loan Isolation Two", "loan-iso-two.localhost");
        var campusOfTwo = await MainCampusPublicIdAsync(two.Id);
        var staffOfTwo = await AddStaffAsync(two.Id, "Omar", "Other");

        TestApp.UseTenant(two.Id);
        var loan = await TestApp.SendAsync<Guid>(new RequestEmployeeLoanCommand { StaffId = staffOfTwo, CampusId = campusOfTwo, Principal = 250m, InstallmentCount = 2, StartRecoveryMonth = StartMonth, Reason = "Medical." });

        TestApp.UseTenant(one.Id);
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<IReadOnlyList<EmployeeLoanDto>>(new GetEmployeeLoansQuery { CampusId = campusOfTwo }));
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(new DecideEmployeeLoanCommand { LoanId = loan, Approve = true }));
    }

    [Test]
    public async Task ShouldRefuseACampusTheUserIsNotAssignedTo()
    {
        var school = await SetUpSchoolAsync("Loan Campus", "loan-campus.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await TestApp.RunAsUserAsync(school.Id, "clerk@loan-campus.localhost", TestApp.AdministratorPassword, []);

        TestApp.UseTenant(school.Id);
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<IReadOnlyList<EmployeeLoanDto>>(new GetEmployeeLoansQuery { CampusId = campus }));
    }

    [Test]
    public async Task ShouldRefuseTheHrPayrollModuleWhenItIsNotEnabledForTheSchool()
    {
        var school = await TestApp.AddSchoolAsync("Loan Module", "loan-module.localhost");
        await TestApp.RunAsUserAsync(school.Id, "admin@loan-module.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        var campus = await MainCampusPublicIdAsync(school.Id);

        TestApp.UseTenant(school.Id);
        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<IReadOnlyList<EmployeeLoanDto>>(new GetEmployeeLoansQuery { CampusId = campus }));
    }

    /// <summary>Reads the security audit rows of one event type for one target, as the master tenant.</summary>
    private static async Task<SecurityAuditEvent> AuditEventAsync(SecurityAuditEventType eventType, Guid target)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.SecurityAuditEvents.SingleAsync(e => e.EventType == eventType && e.TargetId == target.ToString());
    }

    /// <summary>Creates a school with the HR and payroll module and an administrator.</summary>
    private static async Task<EntityIds> SetUpSchoolAsync(string name, string domain)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.HrPayroll]);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        return school;
    }

    /// <summary>Signs in a second administrator, so the requester is not the decider (dual control).</summary>
    private static async Task RunAsSecondApproverAsync(int schoolId, string domain)
    {
        await TestApp.RunAsUserAsync(schoolId, $"approver@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(schoolId);
    }

    /// <summary>Gives a user the View right on HR and payroll across every campus, without Approve.</summary>
    private static async Task GiveViewWithoutApproveAsync(int schoolId, string userId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var role = SchoolRole.Create(schoolId, "HR viewer");
        context.SchoolRoles.Add(role);
        await context.SaveChangesAsync();

        var module = await context.Modules.SingleAsync(m => m.Code == ModuleCode.HrPayroll);
        var campus = await context.Campuses.SingleAsync(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main);
        context.RolePermissions.Add(RolePermission.Create(role, module, campus, allCampuses: true, canView: true, canCreate: false, canEdit: false, canDelete: false, canApprove: false, canExport: false, canViewHistory: false));
        context.AccountRoles.Add(AccountRole.Create(schoolId, userId, role.Id));
        await context.SaveChangesAsync();
    }

    private static async Task<Guid> AddStaffAsync(int schoolId, string firstName, string lastName)
    {
        TestApp.UseTenant(schoolId);
        return await TestApp.SendAsync<Guid>(new CreateUserDetailsCommand { FirstName = firstName, LastName = lastName, UserType = UserType.Teacher });
    }

    private static async Task<Guid> MainCampusPublicIdAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main).Select(c => c.PublicId).SingleAsync();
    }

    [Test]
    public async Task ShouldNumberEachLoanByItsCampusCodeAndTheSchoolSequence()
    {
        var school = await SetUpSchoolAsync("Loan Numbers", "loan-numbers.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var first = await AddStaffAsync(school.Id, "Ayesha", "Teacher");
        var second = await AddStaffAsync(school.Id, "Bilal", "Teacher");

        TestApp.UseTenant(school.Id);
        foreach (var staff in new[] { first, second })
        {
            await TestApp.SendAsync<Guid>(new RequestEmployeeLoanCommand
            {
                StaffId = staff,
                CampusId = campus,
                Principal = 500m,
                InstallmentCount = 2,
                StartRecoveryMonth = StartMonth,
                Reason = "Advance for rent.",
            });
        }

        var rows = await TestApp.SendAsync<IReadOnlyList<EmployeeLoanDto>>(new GetEmployeeLoansQuery { CampusId = campus });
        rows.Count.ShouldBe(2);
        rows.All(r => r.LoanNumber.StartsWith("LN-", StringComparison.Ordinal)).ShouldBeTrue();
        rows.Select(r => r.LoanNumber.Substring(r.LoanNumber.LastIndexOf('-') + 1)).Order().ShouldBe(["0001", "0002"]);
    }
}
