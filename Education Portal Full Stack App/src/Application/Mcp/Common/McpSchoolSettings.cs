using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Mcp.Common;

internal static class McpSchoolSettings
{
    /// <summary>The school's setting row, added when the school has none yet.</summary>
    public static async Task<McpSchoolSetting> GetOrAddAsync(
        this IApplicationDbContext context, int schoolId, CancellationToken cancellationToken)
    {
        var setting = await context.McpSchoolSettings.FirstOrDefaultAsync(s => s.SchoolId == schoolId, cancellationToken);
        if (setting is null)
        {
            setting = new McpSchoolSetting(schoolId);
            context.McpSchoolSettings.Add(setting);
        }

        return setting;
    }
}
