using EducationPortal.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Academics.Commands.PromoteStudents;

/// <summary>Records on the student that a year-end promotion graduated them (EDP-30). The caller saves the change.</summary>
public class GraduatingStudentMarker
{
    private const string Reason = "Graduated at the year-end promotion";

    private readonly IApplicationDbContext _context;

    public GraduatingStudentMarker(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task GraduateAsync(int studentUserDetailsId, DateOnly on, CancellationToken cancellationToken)
    {
        // A student without an admission form has no status to move.
        var profile = await _context.StudentProfiles.FirstOrDefaultAsync(p => p.UserDetailsId == studentUserDetailsId, cancellationToken);
        if (profile?.Graduate(Reason, on) is { } change)
        {
            _context.StudentStatusChanges.Add(change);
        }
    }
}
