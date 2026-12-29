using EducationPortal.Application.Admissions.Commands.AddEnquiryFollowUp;
using EducationPortal.Application.Admissions.Commands.AssignEnquiryOfficer;
using EducationPortal.Application.Admissions.Commands.ApproveAndEnrolEnquiry;
using EducationPortal.Application.Admissions.Commands.ChangeEnquiryStatus;
using EducationPortal.Application.Admissions.Commands.JoinClassWaitlist;
using EducationPortal.Application.Admissions.Queries.GetClassWaitlist;
using EducationPortal.Application.Admissions.Commands.RecordEnquiryAssessmentResult;
using EducationPortal.Application.Admissions.Commands.CreateAdmissionEnquiry;
using EducationPortal.Application.Admissions.Commands.RequestCampusVisit;
using EducationPortal.Application.Admissions.Commands.ScheduleEnquiryAssessment;
using EducationPortal.Application.Admissions.Common;
using EducationPortal.Application.Admissions.Queries.GetAdmissionEnquiries;
using EducationPortal.Application.Admissions.Queries.GetAdmissionEnquiry;
using EducationPortal.Application.Admissions.Queries.GetEnquiryAssessments;
using EducationPortal.Application.Admissions.Queries.GetEnquiryFollowUps;
using EducationPortal.Application.Admissions.Queries.GetEnquiryOfficers;
using EducationPortal.Application.Admissions.Queries.GetEnquiryVisits;
using EducationPortal.Application.Admissions.Queries.GetEnrolmentPreview;
using EducationPortal.Application.Admissions.Queries.GetOfferLetter;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>Admission enquiries of a school's campuses (Admissions module). Each action checks the module and rights first.</summary>
[Route("api/Admissions")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class AdmissionsController(
    IRequestRules rules,
    GetAdmissionEnquiriesQueryHandler getEnquiries,
    GetEnquiryFollowUpsQueryHandler getFollowUps,
    GetEnquiryVisitsQueryHandler getVisits,
    GetClassWaitlistQueryHandler getWaitlist,
    CreateAdmissionEnquiryCommandHandler createEnquiry,
    ChangeEnquiryStatusCommandHandler changeStatus,
    JoinClassWaitlistCommandHandler joinWaitlist,
    AddEnquiryFollowUpCommandHandler addFollowUp,
    RequestCampusVisitCommandHandler requestVisit,
    ApproveAndEnrolEnquiryCommandHandler approveAndEnrol,
    ScheduleEnquiryAssessmentCommandHandler scheduleAssessment,
    RecordEnquiryAssessmentResultCommandHandler recordAssessmentResult,
    GetEnquiryAssessmentsQueryHandler getAssessments,
    AssignEnquiryOfficerCommandHandler assignOfficer,
    GetOfferLetterQueryHandler getOfferLetter,
    GetEnrolmentPreviewQueryHandler getEnrolmentPreview,
    GetEnquiryOfficersQueryHandler getOfficers,
    IOfferLetterRenderer offerLetterRenderer,
    GetAdmissionEnquiryQueryHandler getEnquiry) : ApiControllerBase
{
    [HttpGet("enquiries")]
    [EndpointSummary("List admission enquiries")]
    [EndpointDescription("Returns the enquiries on the campuses the user may view, newest first. Optional filters combine: search (enquiry code, child name, parent name or phone), campus, grade, status, channel and a submitted-date range. Needs the Admissions module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<AdmissionEnquiryDto>>> GetEnquiries(
        [FromQuery] string? search,
        [FromQuery] Guid? campusId,
        [FromQuery] ClassLevel? level,
        [FromQuery] EnquiryStatus? status,
        [FromQuery] EnquiryChannel? channel,
        [FromQuery] Guid? officerId,
        [FromQuery] DateOnly? submittedFrom,
        [FromQuery] DateOnly? submittedTo,
        CancellationToken cancellationToken)
    {
        var query = new GetAdmissionEnquiriesQuery
        {
            Search = search,
            CampusId = campusId,
            Level = level,
            Status = status,
            Channel = channel,
            OfficerId = officerId,
            SubmittedFrom = submittedFrom,
            SubmittedTo = submittedTo,
        };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getEnquiries.Handle(query, cancellationToken));
    }

    [HttpGet("enquiries/{id:guid}")]
    [EndpointSummary("Get an admission enquiry")]
    [EndpointDescription("Returns one enquiry. Needs the Admissions module and the View right on the enquiry's campus.")]
    public async Task<ActionResult<AdmissionEnquiryDto>> GetEnquiry(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetAdmissionEnquiryQuery { EnquiryId = id };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getEnquiry.Handle(query, cancellationToken));
    }

    [HttpGet("officers")]
    [EndpointSummary("List the staff an enquiry can be given to")]
    [EndpointDescription("Returns the staff assigned to a campus the user may view, or to one campus when campusId is given. Needs the Admissions module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<EnquiryOfficerDto>>> GetOfficers([FromQuery] Guid? campusId, CancellationToken cancellationToken)
    {
        var query = new GetEnquiryOfficersQuery { CampusId = campusId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getOfficers.Handle(query, cancellationToken));
    }

    [HttpPost("enquiries")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Record a phone or in-person enquiry")]
    [EndpointDescription("Records an enquiry staff took by phone or in person on a campus the user may create on. Needs the Admissions module and the Create right.")]
    public async Task<ActionResult<Guid>> CreateEnquiry(CreateAdmissionEnquiryCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        return Ok(await createEnquiry.Handle(command, cancellationToken));
    }

    [HttpPost("enquiries/{id:guid}/enrol")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Approve an enquiry and enrol the child")]
    [EndpointDescription("Creates the student and the enrolment in a class offering of the enquiry's campus, takes one seat and marks the enquiry Enrolled. Repeat calls return the same student. Needs the Admissions module with the Approve right and the Students module with the Create right.")]
    public async Task<ActionResult<Guid>> ApproveAndEnrol(Guid id, ApproveAndEnrolEnquiryCommand command, CancellationToken cancellationToken)
    {
        // The route names the enquiry; an id in the body is ignored.
        var request = command with { EnquiryId = id };
        await rules.CheckAsync(request, cancellationToken);
        return Ok(await approveAndEnrol.Handle(request, cancellationToken));
    }

    [HttpPut("enquiries/{id:guid}/status")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [EndpointSummary("Change an enquiry's status")]
    [EndpointDescription("Moves the enquiry forward through its status path. Needs the Admissions module and the Edit right.")]
    public async Task<IActionResult> ChangeEnquiryStatus(Guid id, ChangeEnquiryStatusCommand command, CancellationToken cancellationToken)
    {
        // The route names the enquiry; an id in the body is ignored.
        var request = command with { EnquiryId = id };
        await rules.CheckAsync(request, cancellationToken);
        await changeStatus.Handle(request, cancellationToken);
        return NoContent();
    }

    [HttpPost("enquiries/{id:guid}/waitlist")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [EndpointSummary("Put the child of an enquiry on the waitlist of a full class")]
    public async Task<IActionResult> JoinWaitlist(Guid id, JoinClassWaitlistCommand command, CancellationToken cancellationToken)
    {
        // The route names the enquiry; an id in the body is ignored.
        var request = command with { EnquiryId = id };
        await rules.CheckAsync(request, cancellationToken);
        await joinWaitlist.Handle(request, cancellationToken);
        return NoContent();
    }

    [HttpPost("enquiries/{id:guid}/follow-ups")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [EndpointSummary("Record a follow-up")]
    [EndpointDescription("Records a call, email, visit or note about the enquiry. Needs the Admissions module and the Edit right.")]
    public async Task<IActionResult> AddFollowUp(Guid id, AddEnquiryFollowUpCommand command, CancellationToken cancellationToken)
    {
        var request = command with { EnquiryId = id };
        await rules.CheckAsync(request, cancellationToken);
        await addFollowUp.Handle(request, cancellationToken);
        return NoContent();
    }

    [HttpPut("enquiries/{id:guid}/officer")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [EndpointSummary("Assign an enquiry to a staff member")]
    [EndpointDescription("Gives the enquiry to a principal, teacher or staff member who is assigned to the enquiry's campus. Needs the Admissions module and the Edit right on that campus.")]
    public async Task<IActionResult> AssignOfficer(Guid id, AssignEnquiryOfficerCommand command, CancellationToken cancellationToken)
    {
        // The route names the enquiry; an id in the body is ignored.
        var request = command with { EnquiryId = id };
        await rules.CheckAsync(request, cancellationToken);
        await assignOfficer.Handle(request, cancellationToken);
        return NoContent();
    }

    [HttpPost("enquiries/{id:guid}/visits")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Book a campus visit")]
    [EndpointDescription("Books a visit to a campus at a future time for the enquiry. Needs the Admissions module and the Edit right on the campus.")]
    public async Task<ActionResult<Guid>> RequestVisit(Guid id, RequestCampusVisitCommand command, CancellationToken cancellationToken)
    {
        var request = command with { EnquiryId = id };
        await rules.CheckAsync(request, cancellationToken);
        return Ok(await requestVisit.Handle(request, cancellationToken));
    }

    [HttpGet("enquiries/{id:guid}/assessments")]
    [EndpointSummary("List an enquiry's tests and interviews")]
    [EndpointDescription("Returns the entrance tests and interviews of the enquiry, in the order they are scheduled. Needs the Admissions module and the View right on the campus.")]
    public async Task<ActionResult<IReadOnlyList<EnquiryAssessmentDto>>> GetEnquiryAssessments(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetEnquiryAssessmentsQuery { EnquiryId = id };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getAssessments.Handle(query, cancellationToken));
    }

    [HttpPost("enquiries/{id:guid}/assessments")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Schedule an entrance test or interview")]
    [EndpointDescription("Books a test or interview for an open enquiry, with the maximum marks its score is measured against. Needs the Admissions module and the Create right on the campus.")]
    public async Task<ActionResult<Guid>> ScheduleAssessment(Guid id, ScheduleEnquiryAssessmentCommand command, CancellationToken cancellationToken)
    {
        // The route names the enquiry; an id in the body is ignored.
        var request = command with { EnquiryId = id };
        await rules.CheckAsync(request, cancellationToken);
        return Ok(await scheduleAssessment.Handle(request, cancellationToken));
    }

    [HttpPost("assessments/{id:guid}/result")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [EndpointSummary("Record the score of a test or interview")]
    [EndpointDescription("Records the score (0 to the assessment's maximum marks) and the interviewer's remarks, and marks the assessment Completed. Needs the Admissions module and the Edit right on the campus.")]
    public async Task<IActionResult> RecordAssessmentResult(Guid id, RecordEnquiryAssessmentResultCommand command, CancellationToken cancellationToken)
    {
        // The route names the assessment; an id in the body is ignored.
        var request = command with { AssessmentId = id };
        await rules.CheckAsync(request, cancellationToken);
        await recordAssessmentResult.Handle(request, cancellationToken);
        return NoContent();
    }

    [HttpGet("enquiries/{id:guid}/follow-ups")]
    [EndpointSummary("List an enquiry's follow-ups")]
    [EndpointDescription("Returns the calls, emails, visits and notes recorded for the enquiry, newest first. Needs the Admissions module and the View right on the enquiry's campus.")]
    public async Task<ActionResult<IReadOnlyList<EnquiryFollowUpDto>>> GetFollowUps(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetEnquiryFollowUpsQuery { EnquiryId = id };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getFollowUps.Handle(query, cancellationToken));
    }

    [HttpGet("classes/{id:guid}/waitlist")]
    [EndpointSummary("List the children waiting for a seat in a class")]
    [EndpointDescription("Lists the waitlist of a class in line order. Needs the Admissions module and the View right on the class's campus.")]
    public async Task<ActionResult<IReadOnlyList<ClassWaitlistEntryDto>>> ListWaitlist(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetClassWaitlistQuery { ClassOfferingId = id };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getWaitlist.Handle(query, cancellationToken));
    }

    [HttpGet("enquiries/{id:guid}/visits")]
    [EndpointSummary("List an enquiry's campus visits")]
    [EndpointDescription("Returns the campus visits booked from the enquiry, newest first by scheduled time. Needs the Admissions module and the View right on the enquiry's campus.")]
    public async Task<ActionResult<IReadOnlyList<CampusVisitDto>>> GetVisits(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetEnquiryVisitsQuery { EnquiryId = id };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getVisits.Handle(query, cancellationToken));
    }

    [HttpGet("enquiries/{id:guid}/enrolment-preview")]
    [EndpointSummary("Household match for approving an enquiry")]
    [EndpointDescription("The household the child would join if the enquiry were approved, read from the guardian phone: its code and how many children it holds, or the number of matching households when it is not exactly one. Needs the Admissions module and the View right on the enquiry's campus.")]
    public async Task<ActionResult<EnrolmentPreviewDto>> GetEnrolmentPreview(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetEnrolmentPreviewQuery { EnquiryId = id };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getEnrolmentPreview.Handle(query, cancellationToken));
    }

    [HttpGet("enquiries/{id:guid}/offer-letter")]
    [Produces("application/pdf")]
    [EndpointSummary("The admission offer letter of an enrolled enquiry")]
    [EndpointDescription("The PDF offer letter of a child who has been enrolled from the enquiry. Not found for an enquiry that is not enrolled. Needs the Admissions module and the View right on the enquiry's campus.")]
    public async Task<IActionResult> GetOfferLetter(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetOfferLetterQuery { EnquiryId = id };
        await rules.CheckAsync(query, cancellationToken);
        var letter = await getOfferLetter.Handle(query, cancellationToken);
        return File(offerLetterRenderer.Render(letter), "application/pdf", "offer-letter.pdf");
    }
}
