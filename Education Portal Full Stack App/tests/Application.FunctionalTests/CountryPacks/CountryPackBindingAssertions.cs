using System.Globalization;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.CountryPacks;

/// <summary>What a school's country pack binding leaves behind (EDP-26).</summary>
internal static class CountryPackBindingAssertions
{
    /// <summary>The school is bound to the pack, and the security audit log names it.</summary>
    public static async Task ShouldBeBoundAndRecordedAsync(Guid schoolPublicId, string packCode)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var school = await context.Schools.AsNoTracking().SingleAsync(s => s.PublicId == schoolPublicId);
        school.CountryPackCode.ShouldBe(packCode);
        school.CountryPackVersion.ShouldBe(1);

        var schoolId = school.Id.ToString(CultureInfo.InvariantCulture);
        var records = await context.SecurityAuditEvents.AsNoTracking()
            .Where(e => e.EventType == SecurityAuditEventType.SchoolCountryChanged && e.TargetType == nameof(School) && e.TargetId == schoolId)
            .Select(e => e.Details)
            .ToListAsync();
        records.ShouldContain($"Country pack {packCode} version 1.");
    }
}
