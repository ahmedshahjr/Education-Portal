using System.Globalization;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.CountryPacks;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Infrastructure.Data;

/// <summary>
/// Seeds the platform's country packs (AE, SA, PK and GLOBAL_DEFAULT, version 1) and binds every school that has no pack
/// yet to the pack of its country (EDP-5, EDP-26). It runs on every start-up in every environment, not only in
/// Development, so staging and production get the packs too. It adds only what is missing and binds only unbound
/// schools, so it is safe to run again. A school's binding is written with a security audit event.
/// </summary>
public sealed class CountryPackSeeder
{
    private readonly ApplicationDbContext _context;
    private readonly ITenantSystemScope _systemScope;
    private readonly ISecurityAuditLog _auditLog;

    public CountryPackSeeder(ApplicationDbContext context, ITenantSystemScope systemScope, ISecurityAuditLog auditLog)
    {
        _context = context;
        _systemScope = systemScope;
        _auditLog = auditLog;
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        // A start-up action with no request (ADR-026): it reads and writes schools across every tenant.
        using var systemBypass = _systemScope.Enter();

        await AddMissingPacksAsync(cancellationToken);
        await BindUnboundSchoolsAsync(cancellationToken);
    }

    private async Task AddMissingPacksAsync(CancellationToken cancellationToken)
    {
        var known = await _context.CountryPacks.Select(p => new { p.Code, p.Version }).ToListAsync(cancellationToken);
        var missing = CountryPackCatalog.CreatePacks()
            .Where(p => !known.Any(k => k.Code == p.Code && k.Version == p.Version))
            .ToList();

        if (missing.Count > 0)
        {
            _context.CountryPacks.AddRange(missing);
            await _context.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task BindUnboundSchoolsAsync(CancellationToken cancellationToken)
    {
        var unbound = await _context.Schools
            .Where(s => s.CountryPackCode == null)
            .ToListAsync(cancellationToken);

        if (unbound.Count == 0)
        {
            return;
        }

        var countryCodes = await _context.Countries.ToDictionaryAsync(c => c.Id, c => c.Code, cancellationToken);
        var activePacks = await _context.CountryPacks.Where(p => p.IsActive).ToListAsync(cancellationToken);

        foreach (var school in unbound)
        {
            var countryCode = school.CountryId is { } countryId && countryCodes.TryGetValue(countryId, out var code) ? code : null;
            var pack = CountryPackBinder.ForCountry(countryCode, activePacks);
            school.BindCountryPack(pack.Code, pack.Version);
        }

        await _context.SaveChangesAsync(cancellationToken);

        foreach (var school in unbound)
        {
            await _auditLog.WriteAsync(
                SecurityAuditEventType.SchoolCountryChanged,
                SecurityAuditOutcome.Success,
                targetType: nameof(School),
                targetId: school.Id.ToString(CultureInfo.InvariantCulture),
                details: "Country pack bound by the start-up seed.");
        }
    }
}
