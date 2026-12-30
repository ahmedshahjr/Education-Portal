using EducationPortal.Application.Admissions.Commands.ApproveAndEnrolEnquiry;
using EducationPortal.Application.Admissions.Commands.ChangeEnquiryStatus;
using EducationPortal.Application.Admissions.Commands.CreateAdmissionEnquiry;
using EducationPortal.Application.Admissions.Common;
using EducationPortal.Application.Admissions.Queries.GetAdmissionEnquiries;
using EducationPortal.Application.Admissions.Queries.GetOfferLetter;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Admissions.Commands.CreateSchoolDocument;
using EducationPortal.Application.Admissions.Commands.RecordEnquiryDocument;
using EducationPortal.Application.DataLocks.Commands.SetPeriodCutoff;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Households.Commands.CreateHousehold;
using EducationPortal.Application.StudentAdmissions.Commands.CreateStudentAdmission;
using EducationPortal.Application.Households.Commands.LinkStudentToHousehold;
using EducationPortal.Application.StudentDirectory.Dtos;
using EducationPortal.Application.StudentDirectory.Queries.GetStudentProfile;
using EducationPortal.Application.SchoolPublicPage.Commands.CreateClassOffering;
using EducationPortal.Domain.Constants;
using EducationPortal.Application.Admissions.Commands.AddEnquiryFollowUp;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Admissions;

/// <summary>
/// Approve and enrol an admission enquiry (EDP-29, T-006.2). Covers the valid case, the repeat call, a full class, an unknown
/// class, a closed enquiry, the plain status change that must not enrol, and the denial cases: another school, the
/// Admissions module off, and a campus the user is not assigned to.
/// </summary>
public class ApproveAndEnrolEnquiryTests : TestBase
{
    [Test]
    public async Task ShouldEnrolTheChildInTheClassTakingOneSeatAndMarkTheEnquiryEnrolled()
    {
        var school = await SetUpSchoolAsync("Enrol One", "enrol-one.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));
        var offering = await ClassOfferingAsync(campus, seatsAvailable: 2);

        var studentId = await TestApp.SendAsync<Guid>(ApproveCommand(enquiry, offering));

        var listed = await ListedAsync(enquiry);
        listed.Status.ShouldBe(EnquiryStatus.Enrolled);
        listed.ClosedAt.ShouldNotBeNull();

        await WithContextAsync(async context =>
        {
            var student = await context.UserDetails.SingleAsync(u => u.PublicId == studentId);
            student.UserType.ShouldBe(UserType.Student);
            student.SchoolId.ShouldBe(school.Id);

            (await context.Enrolments.CountAsync(e => e.StudentUserDetailsId == student.Id && e.ClassOfferingId == offering.Id)).ShouldBe(1);
            (await context.ClassOfferings.SingleAsync(o => o.Id == offering.Id)).SeatsAvailable.ShouldBe(1);

            // The child is a member of the enquiry's campus, so campus filters such as the households list include them.
            var membership = await context.UserCampuses.SingleAsync(c => c.UserDetailsId == student.Id);
            (await context.Campuses.SingleAsync(c => c.Id == membership.CampusId)).PublicId.ShouldBe(campus);
        });
    }

    [Test]
    public async Task ShouldCreateTheStudentProfileOnApprovalSoAHouseholdCanLinkTheChild()
    {
        var school = await SetUpSchoolAsync("Enrol Profile", "enrol-profile.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));
        var offering = await ClassOfferingAsync(campus, seatsAvailable: 2);
        var studentId = await TestApp.SendAsync<Guid>(ApproveCommand(enquiry, offering));

        var profile = await TestApp.SendAsync<StudentProfileDto>(new GetStudentProfileQuery(studentId));
        profile.FatherName.ShouldBe("Test Father");
        profile.GuardianPhone.ShouldBe("+923001234567");
        profile.ClassApplied.ShouldBe(ClassLevel.Class1.ToString());

        var family = await TestApp.SendAsync<Guid>(new CreateHouseholdCommand { Code = "HH-APPROVED" });
        await TestApp.SendAsync(new LinkStudentToHouseholdCommand { HouseholdId = family, StudentId = studentId, Reason = "Registration" });
    }

    [Test]
    public async Task ShouldLinkTheApprovedChildToTheSiblingsHouseholdWhenTheGuardianPhoneMatches()
    {
        var school = await SetUpSchoolAsync("Enrol Sibling", "enrol-sibling.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var sibling = await TestApp.SendAsync<Guid>(new CreateStudentAdmissionCommand
        {
            FirstName = "Sara",
            LastName = "Khan",
            DateOfBirth = new DateOnly(2014, 2, 2),
            Gender = Gender.Female,
            FatherName = "Test Father",
            Nationality = "Pakistani",
            Address = "1 Test Road",
            City = "Lahore",
            ClassApplied = "Class 1",
            GuardianPhone = "+923001234567",
            AdmissionDate = DateOnly.FromDateTime(DateTime.UtcNow),
        });
        var family = await TestApp.SendAsync<Guid>(new CreateHouseholdCommand { Code = "HH-SIBLING" });
        await TestApp.SendAsync(new LinkStudentToHouseholdCommand { HouseholdId = family, StudentId = sibling, Reason = "Registration" });

        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));
        var offering = await ClassOfferingAsync(campus, seatsAvailable: 2);
        var studentId = await TestApp.SendAsync<Guid>(ApproveCommand(enquiry, offering));

        (await TestApp.SendAsync<StudentProfileDto>(new GetStudentProfileQuery(studentId))).HouseholdCode.ShouldBe("HH-SIBLING");
    }

    [Test]
    public async Task ShouldRefuseApprovalWhenTheAdmissionsDecisionsPeriodIsLocked()
    {
        var school = await SetUpSchoolAsync("Enrol Locked Decision", "enrol-locked-decision.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));
        var offering = await ClassOfferingAsync(campus, seatsAvailable: 2);
        await TestApp.SendAsync(new SetPeriodCutoffCommand { CampusId = campus, Section = DataLockSection.AdmissionsDecisions, CutoffDate = DataLockRules.Today(TimeProvider.System) });

        await Should.ThrowAsync<DataLockViolationException>(() => TestApp.SendAsync<Guid>(ApproveCommand(enquiry, offering)));

        var listed = await ListedAsync(enquiry);
        listed.Status.ShouldNotBe(EnquiryStatus.Enrolled);
        await WithContextAsync(async context =>
            (await context.ClassOfferings.SingleAsync(o => o.Id == offering.Id)).SeatsAvailable.ShouldBe(2));
    }

    [Test]
    public async Task ShouldRefuseApprovalWhenTheStudentsJoiningPeriodIsLocked()
    {
        var school = await SetUpSchoolAsync("Enrol Locked Joining", "enrol-locked-joining.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));
        var offering = await ClassOfferingAsync(campus, seatsAvailable: 2);
        await TestApp.SendAsync(new SetPeriodCutoffCommand { CampusId = campus, Section = DataLockSection.StudentsJoining, CutoffDate = DataLockRules.Today(TimeProvider.System) });

        await Should.ThrowAsync<DataLockViolationException>(() => TestApp.SendAsync<Guid>(ApproveCommand(enquiry, offering)));

        var listed = await ListedAsync(enquiry);
        listed.Status.ShouldNotBe(EnquiryStatus.Enrolled);
    }

    [Test]
    public async Task ShouldGiveEachAdmittedStudentTheNextAdmissionNumberOfTheCampusAndYear()
    {
        var school = await SetUpSchoolAsync("Enrol Numbers", "enrol-numbers.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var first = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));
        var second = await TestApp.SendAsync<Guid>(new CreateAdmissionEnquiryCommand
        {
            CampusId = campus,
            Level = ClassLevel.Class1,
            Channel = EnquiryChannel.Phone,
            DateOfBirth = DateOnly.FromDateTime(DateTime.UtcNow).AddYears(-8),
            ChildName = "Second Child",
            ParentName = "Second Parent",
            Phone = "+15555550199",
        });
        var offering = await ClassOfferingAsync(campus, seatsAvailable: 2);

        var firstStudent = await TestApp.SendAsync<Guid>(ApproveCommand(first, offering));
        var secondStudent = await TestApp.SendAsync<Guid>(ApproveCommand(second, offering));

        var year = DateTime.UtcNow.Year;
        await WithContextAsync(async context =>
        {
            (await context.UserDetails.SingleAsync(u => u.PublicId == firstStudent)).AdmissionNumber.ShouldBe($"ADM-0001-{year}-0001");
            (await context.UserDetails.SingleAsync(u => u.PublicId == secondStudent)).AdmissionNumber.ShouldBe($"ADM-0001-{year}-0002");
        });
    }

    [Test]
    public async Task ShouldReturnTheSameStudentAndTakeNoSecondSeatWhenApprovedAgain()
    {
        var school = await SetUpSchoolAsync("Enrol Repeat", "enrol-repeat.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));
        var offering = await ClassOfferingAsync(campus, seatsAvailable: 2);

        var first = await TestApp.SendAsync<Guid>(ApproveCommand(enquiry, offering));
        var second = await TestApp.SendAsync<Guid>(ApproveCommand(enquiry, offering));

        second.ShouldBe(first);
        await WithContextAsync(async context =>
        {
            (await context.ClassOfferings.SingleAsync(o => o.Id == offering.Id)).SeatsAvailable.ShouldBe(1);
            (await context.Enrolments.CountAsync(e => e.ClassOfferingId == offering.Id)).ShouldBe(1);
        });
    }

    [Test]
    public async Task ShouldGiveTwoApprovalsAtOnceTheSameStudent()
    {
        var school = await SetUpSchoolAsync("Enrol Race", "enrol-race.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));
        var offering = await ClassOfferingAsync(campus, seatsAvailable: 2);

        var students = await Task.WhenAll(
            TestApp.SendAsync<Guid>(ApproveCommand(enquiry, offering)),
            TestApp.SendAsync<Guid>(ApproveCommand(enquiry, offering)));

        students[1].ShouldBe(students[0]);
        await WithContextAsync(async context =>
        {
            (await context.ClassOfferings.SingleAsync(o => o.Id == offering.Id)).SeatsAvailable.ShouldBe(1);
            (await context.Enrolments.CountAsync(e => e.ClassOfferingId == offering.Id)).ShouldBe(1);
        });
    }

    [Test]
    public async Task ShouldRefuseAFullClassAndLeaveTheEnquiryOpen()
    {
        var school = await SetUpSchoolAsync("Enrol Full", "enrol-full.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));
        var offering = await ClassOfferingAsync(campus, seatsAvailable: 0);

        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(
            () => TestApp.SendAsync<Guid>(ApproveCommand(enquiry, offering)));

        (await ListedAsync(enquiry)).Status.ShouldBe(EnquiryStatus.New);
    }

    [Test]
    public async Task ShouldRefuseAClassThatDoesNotExist()
    {
        var school = await SetUpSchoolAsync("Enrol Unknown Class", "enrol-unknown-class.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));

        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<Guid>(new ApproveAndEnrolEnquiryCommand
        {
            EnquiryId = enquiry,
            ClassOfferingId = Guid.NewGuid(),
            FirstName = "Test",
            LastName = "Child", DateOfBirth = new DateOnly(2015, 4, 1), Gender = Gender.Female, FatherName = "Test Father", Nationality = "Pakistani", Address = "1 Test Road", City = "Lahore", GuardianPhone = "+923001234567",
        }));
    }

    [Test]
    public async Task ShouldRefuseToEnrolAClosedEnquiry()
    {
        var school = await SetUpSchoolAsync("Enrol Closed", "enrol-closed.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));
        await TestApp.SendAsync(new ChangeEnquiryStatusCommand { EnquiryId = enquiry, Status = EnquiryStatus.Closed, ClosingReason = "Parent withdrew the application" });
        var offering = await ClassOfferingAsync(campus, seatsAvailable: 1);

        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(
            () => TestApp.SendAsync<Guid>(ApproveCommand(enquiry, offering)));
    }

    [Test]
    public async Task ShouldNotEnrolThroughAPlainStatusChange()
    {
        var school = await SetUpSchoolAsync("Enrol Bypass", "enrol-bypass.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));

        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(new ChangeEnquiryStatusCommand { EnquiryId = enquiry, Status = EnquiryStatus.Enrolled }));
        (await ListedAsync(enquiry)).Status.ShouldBe(EnquiryStatus.New);
    }

    [Test]
    public async Task ShouldNotEnrolAnotherSchoolsEnquiry()
    {
        var two = await SetUpSchoolAsync("Enrol Two", "enrol-two.localhost");
        var campusOfTwo = await MainCampusPublicIdAsync(two.Id);
        TestApp.UseTenant(two.Id);
        var enquiryOfTwo = await TestApp.SendAsync<Guid>(PhoneEnquiry(campusOfTwo));
        var offeringOfTwo = await ClassOfferingAsync(campusOfTwo, seatsAvailable: 1);

        var one = await SetUpSchoolAsync("Enrol One Isolation", "enrol-iso-one.localhost");
        TestApp.UseTenant(one.Id);

        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<Guid>(ApproveCommand(enquiryOfTwo, offeringOfTwo)));
    }

    [Test]
    public async Task ShouldRefuseEnrolmentWhenTheAdmissionsModuleIsOff()
    {
        var school = await TestApp.AddSchoolAsync("Enrol Module Off", "enrol-module-off.localhost");
        await TestApp.RunAsUserAsync(school.Id, "admin@enrol-module-off.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<Guid>(new ApproveAndEnrolEnquiryCommand
        {
            EnquiryId = Guid.NewGuid(),
            ClassOfferingId = Guid.NewGuid(),
            FirstName = "Test",
            LastName = "Child", DateOfBirth = new DateOnly(2015, 4, 1), Gender = Gender.Female, FatherName = "Test Father", Nationality = "Pakistani", Address = "1 Test Road", City = "Lahore", GuardianPhone = "+923001234567",
        }));
    }

    [Test]
    public async Task ShouldRefuseEnrolmentOnACampusTheUserIsNotAssignedTo()
    {
        var school = await SetUpSchoolAsync("Enrol Unassigned", "enrol-unassigned.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));
        var offering = await ClassOfferingAsync(campus, seatsAvailable: 1);

        await TestApp.RunAsUserAsync(school.Id, "clerk@enrol-unassigned.localhost", TestApp.AdministratorPassword, []);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<Guid>(ApproveCommand(enquiry, offering)));
    }

    [Test]
    public async Task ShouldGiveTheOfferLetterOfAnEnrolledChild()
    {
        var school = await SetUpSchoolAsync("Offer Letter", "offer-letter.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));
        var offering = await ClassOfferingAsync(campus, seatsAvailable: 1);
        await TestApp.SendAsync<Guid>(ApproveCommand(enquiry, offering));

        var letter = await TestApp.SendAsync<OfferLetterDto>(new GetOfferLetterQuery { EnquiryId = enquiry });

        letter.StudentName.ShouldNotBeNullOrWhiteSpace();
        letter.AdmissionNumber.ShouldStartWith("ADM-");
        letter.SchoolName.ShouldNotBeNullOrWhiteSpace();
        letter.CampusName.ShouldNotBeNullOrWhiteSpace();
        letter.AcademicYear.ShouldNotBeNullOrWhiteSpace();
    }

    [Test]
    public async Task ShouldNotGiveAnOfferLetterBeforeTheChildIsEnrolled()
    {
        var school = await SetUpSchoolAsync("Offer Open", "offer-open.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));

        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<OfferLetterDto>(new GetOfferLetterQuery { EnquiryId = enquiry }));
    }

    [Test]
    public async Task ShouldNotGiveAnotherSchoolsOfferLetter()
    {
        var two = await SetUpSchoolAsync("Offer Two", "offer-two.localhost");
        var campusOfTwo = await MainCampusPublicIdAsync(two.Id);
        TestApp.UseTenant(two.Id);
        var enquiryOfTwo = await TestApp.SendAsync<Guid>(PhoneEnquiry(campusOfTwo));
        var offeringOfTwo = await ClassOfferingAsync(campusOfTwo, seatsAvailable: 1);
        await TestApp.SendAsync<Guid>(ApproveCommand(enquiryOfTwo, offeringOfTwo));

        var one = await SetUpSchoolAsync("Offer One", "offer-iso-one.localhost");
        TestApp.UseTenant(one.Id);

        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<OfferLetterDto>(new GetOfferLetterQuery { EnquiryId = enquiryOfTwo }));
    }

    [Test]
    public async Task ShouldRefuseTheOfferLetterOnACampusTheUserIsNotAssignedTo()
    {
        var school = await SetUpSchoolAsync("Offer Unassigned", "offer-unassigned.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));
        var offering = await ClassOfferingAsync(campus, seatsAvailable: 1);
        await TestApp.SendAsync<Guid>(ApproveCommand(enquiry, offering));

        await TestApp.RunAsUserAsync(school.Id, "clerk@offer-unassigned.localhost", TestApp.AdministratorPassword, []);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<OfferLetterDto>(new GetOfferLetterQuery { EnquiryId = enquiry }));
    }

    [Test]
    public async Task ShouldRefuseTheOfferLetterWhenTheAdmissionsModuleIsOff()
    {
        var school = await TestApp.AddSchoolAsync("Offer Module Off", "offer-module-off.localhost");
        await TestApp.RunAsUserAsync(school.Id, "admin@offer-module-off.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<OfferLetterDto>(new GetOfferLetterQuery { EnquiryId = Guid.NewGuid() }));
    }

    [Test]
    public async Task ShouldRefuseTheApprovalWhenACriticalDocumentIsMissing()
    {
        var school = await SetUpSchoolAsync("Enrol Critical", "enrol-critical.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<Guid>(new CreateSchoolDocumentCommand { Name = "Birth certificate", IsCritical = true });
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));
        var offering = await ClassOfferingAsync(campus, seatsAvailable: 2);

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(ApproveCommand(enquiry, offering)));

        (await ListedAsync(enquiry)).Status.ShouldNotBe(EnquiryStatus.Enrolled);
    }

    [Test]
    public async Task ShouldEnrolAChildAsProvisionalWhenANonCriticalDocumentIsMissing()
    {
        var school = await SetUpSchoolAsync("Enrol Provisional", "enrol-provisional.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<Guid>(new CreateSchoolDocumentCommand { Name = "Previous school report", IsCritical = false });
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));
        var offering = await ClassOfferingAsync(campus, seatsAvailable: 2);
        var until = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(30);

        var studentId = await TestApp.SendAsync<Guid>(ApproveCommand(enquiry, offering) with { ProvisionalUntil = until });

        await WithContextAsync(async context =>
        {
            var student = await context.UserDetails.SingleAsync(u => u.PublicId == studentId);
            var enrolment = await context.Enrolments.SingleAsync(e => e.StudentUserDetailsId == student.Id && e.ClassOfferingId == offering.Id);
            enrolment.ProvisionalUntil.ShouldBe(until);
        });
    }

    [Test]
    public async Task ShouldRefuseAProvisionalApprovalWithoutADeadline()
    {
        var school = await SetUpSchoolAsync("Enrol No Deadline", "enrol-no-deadline.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<Guid>(new CreateSchoolDocumentCommand { Name = "Previous school report", IsCritical = false });
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));
        var offering = await ClassOfferingAsync(campus, seatsAvailable: 2);

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(ApproveCommand(enquiry, offering)));
    }

    [Test]
    public async Task ShouldRefuseAProvisionalDeadlineThatIsNotInTheFuture()
    {
        var school = await SetUpSchoolAsync("Enrol Past Deadline", "enrol-past-deadline.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<Guid>(new CreateSchoolDocumentCommand { Name = "Previous school report", IsCritical = false });
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));
        var offering = await ClassOfferingAsync(campus, seatsAvailable: 2);
        var yesterday = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1);

        await Should.ThrowAsync<ValidationException>(() =>
            TestApp.SendAsync<Guid>(ApproveCommand(enquiry, offering) with { ProvisionalUntil = yesterday }));
    }

    [Test]
    public async Task ShouldNotMarkAFullyDocumentedChildProvisional()
    {
        var school = await SetUpSchoolAsync("Enrol Documented", "enrol-documented.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var birth = await TestApp.SendAsync<Guid>(new CreateSchoolDocumentCommand { Name = "Birth certificate", IsCritical = true });
        var report = await TestApp.SendAsync<Guid>(new CreateSchoolDocumentCommand { Name = "Previous school report", IsCritical = false });
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));
        await TestApp.SendAsync<Guid>(new RecordEnquiryDocumentCommand { EnquiryId = enquiry, DocumentId = birth });
        await TestApp.SendAsync<Guid>(new RecordEnquiryDocumentCommand { EnquiryId = enquiry, DocumentId = report });
        var offering = await ClassOfferingAsync(campus, seatsAvailable: 2);

        var studentId = await TestApp.SendAsync<Guid>(ApproveCommand(enquiry, offering));

        await WithContextAsync(async context =>
        {
            var student = await context.UserDetails.SingleAsync(u => u.PublicId == studentId);
            var enrolment = await context.Enrolments.SingleAsync(e => e.StudentUserDetailsId == student.Id && e.ClassOfferingId == offering.Id);
            enrolment.ProvisionalUntil.ShouldBeNull();
        });
    }

    [Test]
    public async Task ShouldStartAHouseholdAndTheStatusHistoryWhenNoSiblingMatches()
    {
        var school = await SetUpSchoolAsync("Enrol New Family", "enrol-new-family.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));
        var offering = await ClassOfferingAsync(campus, seatsAvailable: 2);

        var studentId = await TestApp.SendAsync<Guid>(ApproveCommand(enquiry, offering));

        var profile = await TestApp.SendAsync<StudentProfileDto>(new GetStudentProfileQuery(studentId));
        profile.HouseholdCode.ShouldNotBeNull();
        profile.HouseholdCode.ShouldStartWith("ADM-");
        var first = profile.StatusHistory.ShouldHaveSingleItem();
        first.To.ShouldBe(StudentStatus.Active);
        first.EffectiveDate.ShouldBe(DataLockRules.Today(TimeProvider.System));
        var guardian = profile.Guardians.ShouldHaveSingleItem();
        guardian.Name.ShouldBe("Test Father");
        guardian.HasLegalCustody.ShouldBeFalse();
    }

    [Test]
    public async Task ShouldRefuseEnquiryWorkWhenTheAdmissionsEnquiriesPeriodIsLocked()
    {
        var school = await SetUpSchoolAsync("Enquiry Locked", "enquiry-locked.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));
        await TestApp.SendAsync(new SetPeriodCutoffCommand { CampusId = campus, Section = DataLockSection.AdmissionsEnquiries, CutoffDate = DataLockRules.Today(TimeProvider.System) });

        await Should.ThrowAsync<DataLockViolationException>(() => TestApp.SendAsync<Guid>(PhoneEnquiry(campus)));
        await Should.ThrowAsync<DataLockViolationException>(() => TestApp.SendAsync(new ChangeEnquiryStatusCommand { EnquiryId = enquiry, Status = EnquiryStatus.Contacted }));
        await Should.ThrowAsync<DataLockViolationException>(() => TestApp.SendAsync(new AddEnquiryFollowUpCommand { EnquiryId = enquiry, Kind = FollowUpKind.Call, Note = "Called back" }));

        (await ListedAsync(enquiry)).Status.ShouldNotBe(EnquiryStatus.Contacted);
    }

    private static ApproveAndEnrolEnquiryCommand ApproveCommand(Guid enquiry, ClassOfferingRef offering) => new()
    {
        EnquiryId = enquiry,
        ClassOfferingId = offering.PublicId,
        FirstName = "Test",
        MiddleName = "Ahmed",
        LastName = "Child",
        DateOfBirth = new DateOnly(2015, 4, 1),
        Gender = Gender.Female,
        FatherName = "Test Father",
        Nationality = "Pakistani",
        Address = "1 Test Road",
        City = "Lahore",
        GuardianPhone = "+923001234567",
    };

    private static CreateAdmissionEnquiryCommand PhoneEnquiry(Guid campus) => new()
    {
        CampusId = campus,
        Level = ClassLevel.Class1,
        Channel = EnquiryChannel.Phone,
        DateOfBirth = DateOnly.FromDateTime(DateTime.UtcNow).AddYears(-8),
        ChildName = "Test Child",
        ParentName = "Test Parent",
        Phone = "+15555550100",
    };

    private static async Task<AdmissionEnquiryDto> ListedAsync(Guid id)
    {
        var list = await TestApp.SendAsync<IReadOnlyList<AdmissionEnquiryDto>>(new GetAdmissionEnquiriesQuery());
        return list.Single(e => e.Id == id);
    }

    /// <summary>Creates a class offering on the campus and returns its internal id and public id.</summary>
    private static async Task<ClassOfferingRef> ClassOfferingAsync(Guid campus, int seatsAvailable)
    {
        var publicId = await TestApp.SendAsync<Guid>(new CreateClassOfferingCommand
        {
            CampusId = campus,
            Level = ClassLevel.Class1,
            AcademicYear = "2026-27",
            MonthlyFee = 1000,
            CurrencyCode = "USD",
            SeatsTotal = 2,
            SeatsAvailable = seatsAvailable,
            Status = AdmissionStatus.Open,
            ShowFee = true,
        });

        ClassOfferingRef reference = default!;
        await WithContextAsync(async context =>
        {
            var offering = await context.ClassOfferings.SingleAsync(o => o.PublicId == publicId);
            reference = new ClassOfferingRef(offering.Id, offering.PublicId);
        });
        return reference;
    }

    /// <summary>A school with the Admissions module and an administrator who may act on every campus.</summary>
    private static async Task<EntityIds> SetUpSchoolAsync(string name, string domain)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Admissions]);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        return school;
    }

    private static async Task<Guid> MainCampusPublicIdAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main).Select(c => c.PublicId).SingleAsync();
    }

    private static async Task WithContextAsync(Func<ApplicationDbContext, Task> action)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        await action(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>());
    }

    private sealed record ClassOfferingRef(int Id, Guid PublicId);
}
