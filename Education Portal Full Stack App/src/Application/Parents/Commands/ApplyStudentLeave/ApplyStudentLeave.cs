using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Parents.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Parents.Commands.ApplyStudentLeave;

/// <summary>
/// A linked parent sends a leave request for one child (EDP-65). The request is recorded on the child's campus and starts
/// pending. Any other child is refused with 403. Needs the Parent communication module and the Create right.
/// </summary>
[Authorize(Module = ModuleCode.ParentCommunication, Right = AccessRight.Create)]
public record ApplyStudentLeaveCommand
{
    public Guid StudentId { get; init; }

    public DateOnly StartDate { get; init; }

    public DateOnly EndDate { get; init; }

    public string Reason { get; init; } = string.Empty;
}

public class ApplyStudentLeaveCommandValidator : AbstractValidator<ApplyStudentLeaveCommand>
{
    public ApplyStudentLeaveCommandValidator()
    {
        RuleFor(c => c.StudentId).NotEmpty();
        RuleFor(c => c.StartDate).NotEqual(default(DateOnly));
        RuleFor(c => c.EndDate).NotEqual(default(DateOnly)).GreaterThanOrEqualTo(c => c.StartDate);
        RuleFor(c => c.Reason).NotEmpty().MaximumLength(StudentLeaveRequest.ReasonMaxLength);
    }
}

public class ApplyStudentLeaveCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;
    private readonly TimeProvider _clock;

    public ApplyStudentLeaveCommandHandler(IApplicationDbContext context, IIdentityService identityService, IUser user, TimeProvider clock)
    {
        _context = context;
        _identityService = identityService;
        _user = user;
        _clock = clock;
    }

    public async Task<Guid> Handle(ApplyStudentLeaveCommand request, CancellationToken cancellationToken)
    {
        var parentId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty)
            ?? throw new ForbiddenAccessException();
        var studentId = await _context.UserDetails.ResolveIdAsync(request.StudentId, cancellationToken);
        var link = await ParentChildren.RequireAcademicLinkAsync(_context, parentId, studentId, cancellationToken);

        // The request is recorded on the child's campus. A child with no campus cannot be given leave (fail closed).
        var campusId = await _context.UserCampuses
            .AsNoTracking()
            .Where(uc => uc.UserDetailsId == studentId)
            .OrderBy(uc => uc.CampusId)
            .Select(uc => (int?)uc.CampusId)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new ForbiddenAccessException();

        var leave = StudentLeaveRequest.Create(
            link.SchoolId,
            campusId,
            studentId,
            parentId,
            request.StartDate,
            request.EndDate,
            request.Reason);
        _context.StudentLeaveRequests.Add(leave);
        await LeaveRequestNotifications.QueueAsync(_context, _identityService, leave, studentId, _clock.GetUtcNow(), cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        return leave.PublicId;
    }
}
