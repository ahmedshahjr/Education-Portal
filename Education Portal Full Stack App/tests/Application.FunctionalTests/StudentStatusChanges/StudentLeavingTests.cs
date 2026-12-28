using EducationPortal.Application.Academics.Commands.EnrolStudent;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.DataLocks.Commands.SetPeriodCutoff;
using EducationPortal.Application.Fees.Commands.CollectFeePayment;
using EducationPortal.Application.FunctionalTests.Fees;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.StudentStatusChanges.Commands.ChangeStudentStatus;
using EducationPortal.Application.StudentStatusChanges.Common;
using EducationPortal.Application.StudentStatusChanges.Queries.GetStudentLeavingClearance;
using EducationPortal.Application.StudentStatusChanges.Queries.GetStudentTransferCertificates;
using EducationPortal.Application.StudentStatusChanges.Queries.GetTransferCertificateDocument;
using EducationPortal.Domain.Enums;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.StudentStatusChanges;

/// <summary>
/// What blocks a student from leaving (library, assets, fees and the withdrawal period lock), the clearance screen's reads and
/// the issued Transfer Certificates (EDP-30). Covers the denial cases: another school, a campus the user is not assigned to
/// and a user without the Approve right.
/// </summary>
public class StudentLeavingTests : TestBase
{
    [Test]
    public async Task ShouldRefuseLeavingWhileTheStudentOwesFeesAndAllowItOnceTheyArePaid()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Leaving Fees", "leaving-fees.localhost");
        var student = await CollectFeePaymentTests.AdmitAsync("Ali", "Khan", "+15555550921", "Class 1", campus);
        var invoice = await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");
        // A student is checked on the campuses of their enrolment, so the student joins a class on the campus.
        await TestApp.SendAsync<Guid>(new EnrolStudentCommand { StudentId = student, ClassOfferingId = await ChangeStudentStatusTests.ClassOfferingAsync(campus) });
        var effective = ChangeStudentStatusTests.Admitted;

        var owed = await TestApp.SendAsync<StudentLeavingBlockersDto>(new GetStudentLeavingClearanceQuery(student));
        owed.FeesOutstanding.ShouldBe(invoice.Balance);
        owed.CanLeave.ShouldBeFalse();
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<StudentStatusChangeDto>(ChangeStudentStatusTests.Change(student, StudentStatus.Withdrawn, "Leaving", effective)));

        await TestApp.SendAsync(new CollectFeePaymentCommand { InvoiceId = invoice.Id, Amount = invoice.Balance, Method = PaymentMethod.Cash, ReceivedOn = effective, IdempotencyKey = Guid.NewGuid() });
        (await TestApp.SendAsync<StudentLeavingBlockersDto>(new GetStudentLeavingClearanceQuery(student))).CanLeave.ShouldBeTrue();

        var left = await TestApp.SendAsync<StudentStatusChangeDto>(ChangeStudentStatusTests.Change(student, StudentStatus.Withdrawn, "Leaving", effective));
        left.TransferCertificateNumber.ShouldNotBeNull();
    }

    [Test]
    public async Task ShouldRefuseWithdrawalInsideAClosedWithdrawalPeriod()
    {
        var school = await ChangeStudentStatusTests.SetUpSchoolAsync("Leaving Lock", "leaving-lock.localhost");
        var campus = await ChangeStudentStatusTests.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var student = await ChangeStudentStatusTests.AdmitAndEnrolAsync(await ChangeStudentStatusTests.ClassOfferingAsync(campus), "Ali", "Khan");
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        await TestApp.SendAsync(new SetPeriodCutoffCommand { CampusId = campus, Section = DataLockSection.StudentsWithdrawals, CutoffDate = today });

        await Should.ThrowAsync<DataLockViolationException>(() => TestApp.SendAsync<StudentStatusChangeDto>(ChangeStudentStatusTests.Change(student, StudentStatus.Withdrawn, "Closed period", today)));
        (await TestApp.SendAsync<StudentLeavingBlockersDto>(new GetStudentLeavingClearanceQuery(student))).CanLeave.ShouldBeTrue();
    }

    [Test]
    public async Task ShouldListAndPrintTheTransferCertificateAfterLeaving()
    {
        var school = await ChangeStudentStatusTests.SetUpSchoolAsync("Leaving Print", "leaving-print.localhost");
        var campus = await ChangeStudentStatusTests.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var student = await ChangeStudentStatusTests.AdmitAndEnrolAsync(await ChangeStudentStatusTests.ClassOfferingAsync(campus), "Ali", "Khan");

        var left = await TestApp.SendAsync<StudentStatusChangeDto>(ChangeStudentStatusTests.Change(student, StudentStatus.Withdrawn, "Family moved abroad"));
        var number = left.TransferCertificateNumber!;

        var list = await TestApp.SendAsync<IReadOnlyList<TransferCertificateItemDto>>(new GetStudentTransferCertificatesQuery(student));
        list.Select(i => i.Number).ShouldBe([number]);

        var document = await TestApp.SendAsync<TransferCertificateDocumentDto>(new GetTransferCertificateDocumentQuery(student, number));
        document.SchoolName.ShouldBe("Leaving Print");
        document.StudentName.ShouldBe("Ali Khan");
        document.Number.ShouldBe(number);
        document.Status.ShouldBe(StudentStatus.Withdrawn);
        document.LeftOn.ShouldBe(ChangeStudentStatusTests.Admitted.AddDays(30));
    }

    [Test]
    public async Task ShouldNotShowAnotherSchoolsOrUnassignedCampusesStudentsOrCertificates()
    {
        var one = await ChangeStudentStatusTests.SetUpSchoolAsync("Leaving Iso One", "leaving-iso-one.localhost");
        var campusOfOne = await ChangeStudentStatusTests.MainCampusPublicIdAsync(one.Id);
        TestApp.UseTenant(one.Id);
        var studentOfOne = await ChangeStudentStatusTests.AdmitAndEnrolAsync(await ChangeStudentStatusTests.ClassOfferingAsync(campusOfOne), "Ali", "Khan");
        var left = await TestApp.SendAsync<StudentStatusChangeDto>(ChangeStudentStatusTests.Change(studentOfOne, StudentStatus.Withdrawn, "Left"));

        var two = await ChangeStudentStatusTests.SetUpSchoolAsync("Leaving Iso Two", "leaving-iso-two.localhost");
        TestApp.UseTenant(two.Id);
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<IReadOnlyList<TransferCertificateItemDto>>(new GetStudentTransferCertificatesQuery(studentOfOne)));
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<TransferCertificateDocumentDto>(new GetTransferCertificateDocumentQuery(studentOfOne, left.TransferCertificateNumber!)));

        // A user who may view the Students module but is not assigned to the student's campus, and one who may view but not approve.
        TestApp.UseTenant(one.Id);
        var clerk = await TestApp.RunAsUserAsync(one.Id, "clerk@leaving-iso-one.localhost", TestApp.AdministratorPassword, []);
        await ChangeStudentStatusTests.GiveRightsAsync(one.Id, clerk, ModuleCode.Students, view: true, edit: false, approve: true, assignMainCampus: false);
        TestApp.UseTenant(one.Id);
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<IReadOnlyList<TransferCertificateItemDto>>(new GetStudentTransferCertificatesQuery(studentOfOne)));

        var viewer = await TestApp.RunAsUserAsync(one.Id, "viewer@leaving-iso-one.localhost", TestApp.AdministratorPassword, []);
        await ChangeStudentStatusTests.GiveRightsAsync(one.Id, viewer, ModuleCode.Students, view: true, edit: false, approve: false, assignMainCampus: true);
        TestApp.UseTenant(one.Id);
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<StudentLeavingBlockersDto>(new GetStudentLeavingClearanceQuery(studentOfOne)));
    }
}
