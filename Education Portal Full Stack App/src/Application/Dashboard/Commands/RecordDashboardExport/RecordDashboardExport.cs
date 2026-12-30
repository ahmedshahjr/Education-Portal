using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Dashboard.Queries.GetDashboardKpis;
using EducationPortal.Domain.Enums;
using FluentValidation;

namespace EducationPortal.Application.Dashboard.Commands.RecordDashboardExport;

/// <summary>
/// Writes a dashboard export to the security audit log (SEC-LOG-03, EDP-50). The file is built in the browser from the cards on
/// screen, so the app records the export before it writes the file. The campus and period are checked as for the cards.
/// </summary>
[Authorize]
public sealed record RecordDashboardExportCommand
{
    public DashboardExportFormat Format { get; init; }

    /// <summary>The campus on screen. Optional.</summary>
    public Guid? CampusId { get; init; }

    public DateOnly? FromDate { get; init; }

    public DateOnly? ToDate { get; init; }

    /// <summary>The card set on screen.</summary>
    public DashboardView View { get; init; } = DashboardView.All;
}

public class RecordDashboardExportCommandValidator : AbstractValidator<RecordDashboardExportCommand>
{
    public RecordDashboardExportCommandValidator()
    {
        RuleFor(c => c.Format).IsInEnum();
        RuleFor(c => c.View).IsInEnum();
        RuleFor(c => c.ToDate).Must((c, to) => to is null || c.FromDate is null || to >= c.FromDate);
    }
}

public class RecordDashboardExportCommandHandler
{
    private readonly GetDashboardKpisQueryHandler _kpis;
    private readonly ISecurityAuditLog _auditLog;

    public RecordDashboardExportCommandHandler(GetDashboardKpisQueryHandler kpis, ISecurityAuditLog auditLog)
    {
        _kpis = kpis;
        _auditLog = auditLog;
    }

    public async Task Handle(RecordDashboardExportCommand request, CancellationToken cancellationToken)
    {
        // Reading the cards again applies the same campus and rights checks, and counts what the user may export.
        var kpis = await _kpis.Handle(
            new GetDashboardKpisQuery { CampusId = request.CampusId, FromDate = request.FromDate, ToDate = request.ToDate, View = request.View },
            cancellationToken);

        await _auditLog.WriteAsync(
            SecurityAuditEventType.DashboardExported,
            SecurityAuditOutcome.Success,
            details: $"format={request.Format};cards={kpis.Cards.Count + kpis.MoneyCards.Count}");
    }
}
