using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation.Results;

namespace EducationPortal.Application.Parents.Commands.CancelStudentLeave;

/// <summary>
/// The parent who sent a leave request withdraws it while it is pending (EDP-65). A decided request is immutable. Any other
/// parent's request is refused with 403. Needs the Parent communication module and the Create right.
/// </summary>
[Authorize(Module = ModuleCode.ParentCommunication, Right = AccessRight.Create)]
public record CancelStudentLeaveCommand
{
    public Guid LeaveRequestId { get; init; }
}

public class CancelStudentLeaveCommandHandler(IApplicationDbContext context, IIdentityService identityService, IUser user)
{
    public async Task Handle(CancelStudentLeaveCommand request, CancellationToken cancellationToken)
    {
        var parentId = await identityService.FindPersonIdOfAccountAsync(user.Id ?? string.Empty)
            ?? throw new ForbiddenAccessException();

        var leave = await context.StudentLeaveRequests
            .SingleOrDefaultAsync(r => r.PublicId == request.LeaveRequestId, cancellationToken)
            ?? throw new NotFoundException(request.LeaveRequestId.ToString(), nameof(StudentLeaveRequest));

        if (leave.RequestedByUserDetailsId != parentId)
        {
            throw new ForbiddenAccessException();
        }

        // A decided request is final: refuse it with a message the form can show, not a server error.
        if (leave.Status != LeaveStatus.Pending)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.LeaveRequestId), ValidationMessages.LeaveRequestNotPending)]);
        }

        leave.Cancel(parentId);
        await context.SaveChangesAsync(cancellationToken);
    }
}
