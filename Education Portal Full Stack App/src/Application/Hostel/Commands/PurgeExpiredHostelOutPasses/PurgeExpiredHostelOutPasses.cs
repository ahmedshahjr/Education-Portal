using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Hostel.Common;
using EducationPortal.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Hostel.Commands.PurgeExpiredHostelOutPasses;

/// <summary>
/// The daily retention purge (EDP-89, ADR-028), run by the scheduled job as the master tenant; it is not an endpoint. A boarder's
/// out-passes are deleted once <see cref="RetentionMonths"/> have passed since the boarder left the school. A boarder who is still
/// enrolled keeps them, and so does one whose leaving date is not recorded (fail closed).
/// </summary>
public sealed record PurgeExpiredHostelOutPassesCommand
{
    /// <summary>Months after the leaving date that the passes are kept.</summary>
    public int RetentionMonths { get; init; } = HostelOutPassRetentionOptions.DefaultRetentionMonths;

    /// <summary>The day the purge runs, in UTC.</summary>
    public DateOnly Today { get; init; }
}

public class PurgeExpiredHostelOutPassesCommandValidator : AbstractValidator<PurgeExpiredHostelOutPassesCommand>
{
    public PurgeExpiredHostelOutPassesCommandValidator()
    {
        RuleFor(c => c.RetentionMonths).InclusiveBetween(1, 120);
    }
}

public class PurgeExpiredHostelOutPassesCommandHandler
{
    private readonly IApplicationDbContext _context;

    public PurgeExpiredHostelOutPassesCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    /// <summary>Deletes the due passes and returns how many rows were removed. Only the count leaves this method.</summary>
    public async Task<int> Handle(PurgeExpiredHostelOutPassesCommand request, CancellationToken cancellationToken)
    {
        var cutoff = request.Today.AddMonths(-request.RetentionMonths);

        // The leaving date of each student: the latest withdrawal or transfer out of the school.
        var leavers = await _context.StudentStatusChanges.AsNoTracking()
            .Where(c => c.To == StudentStatus.Withdrawn || c.To == StudentStatus.TransferredOut || c.To == StudentStatus.Graduated)
            .GroupBy(c => new { c.SchoolId, c.StudentUserDetailsId })
            .Select(g => new { g.Key.SchoolId, g.Key.StudentUserDetailsId, LeftOn = g.Max(c => c.EffectiveDate) })
            .Where(l => l.LeftOn <= cutoff)
            .ToListAsync(cancellationToken);

        // A student who is enrolled now is never purged, whatever their old leaving date says.
        var stillOut = (await _context.StudentProfiles.AsNoTracking()
            .Where(p => p.Status == StudentStatus.Withdrawn || p.Status == StudentStatus.TransferredOut || p.Status == StudentStatus.Graduated)
            .Select(p => new { p.SchoolId, p.UserDetailsId })
            .ToListAsync(cancellationToken))
            .Select(p => (p.SchoolId, p.UserDetailsId))
            .ToHashSet();

        var removed = 0;
        foreach (var leaver in leavers.Where(l => stillOut.Contains((l.SchoolId, l.StudentUserDetailsId))))
        {
            var passes = await _context.HostelOutPasses
                .Where(p => p.SchoolId == leaver.SchoolId && p.StudentUserDetailsId == leaver.StudentUserDetailsId)
                .ToListAsync(cancellationToken);
            _context.HostelOutPasses.RemoveRange(passes);
            removed += passes.Count;
        }

        if (removed > 0)
        {
            await _context.SaveChangesAsync(cancellationToken);
        }

        return removed;
    }
}
