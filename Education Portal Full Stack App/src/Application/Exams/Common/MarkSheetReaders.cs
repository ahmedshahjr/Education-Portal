using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Exams.Common;

/// <summary>
/// Who may open a mark sheet (EDP-63): a teacher reads only the sheets of their own courses, unless their roles also let them
/// approve marks on that campus. Other staff with the Exams View right, and administrators, read every sheet of the campus.
/// </summary>
public interface IMarkSheetReaders
{
    Task EnsureMayReadAsync(int courseTeacherUserDetailsId, int campusId, CancellationToken cancellationToken);
}

public sealed class MarkSheetReaders : IMarkSheetReaders
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public MarkSheetReaders(IApplicationDbContext context, ICampusAccess campusAccess, IIdentityService identityService, IUser user)
    {
        _campusAccess = campusAccess;
        _context = context;
        _identityService = identityService;
        _user = user;
    }

    public async Task EnsureMayReadAsync(int courseTeacherUserDetailsId, int campusId, CancellationToken cancellationToken)
    {
        if (_user.Roles?.Contains(Roles.Administrator) ?? false)
        {
            return;
        }

        var personId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty);
        if (personId is null || personId == courseTeacherUserDetailsId
            || !await _context.UserDetails.AnyAsync(u => u.Id == personId && u.UserType == UserType.Teacher, cancellationToken))
        {
            return;
        }

        // Throws the same 403 when the teacher has no approval right on this campus.
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.Exams, AccessRight.Approve, cancellationToken);
    }
}
