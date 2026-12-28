using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Library.Common;

/// <summary>The rules that apply to a school's library: its saved settings, or the defaults when it has not changed them.</summary>
public static class LibrarySettingsLookup
{
    public static async Task<LibrarySettings> ForSchoolAsync(IApplicationDbContext context, int schoolId, CancellationToken cancellationToken) =>
        await context.LibrarySettings.AsNoTracking().FirstOrDefaultAsync(s => s.SchoolId == schoolId, cancellationToken)
        ?? LibrarySettings.Defaults(schoolId);
}
