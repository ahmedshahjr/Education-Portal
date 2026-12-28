using EducationPortal.Application.Clubs.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Ardalis.GuardClauses;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace EducationPortal.Application.Clubs.Commands.UpdateClub;

/// <summary>
/// Changes a club's details: name (unique on its campus), description, category, schedule, seats and faculty advisor. The seats
/// may not go below the current roster. Needs the Academic setup module with the Edit right. Audited (SEC-LOG-03).
/// </summary>
[Authorize(Module = ModuleCode.AcademicSetup, Right = AccessRight.Edit)]
[Authorize(Module = ModuleCode.Clubs)]
public record UpdateClubCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The club's public id, taken from the route.</summary>
    public Guid ClubId { get; init; }

    public string Name { get; init; } = string.Empty;

    public string? Description { get; init; }

    public ClubCategory Category { get; init; } = ClubCategory.Other;

    public string? Schedule { get; init; }

    public int SeatCapacity { get; init; }

    public Guid? FacultyAdvisorId { get; init; }
}

public class UpdateClubCommandValidator : AbstractValidator<UpdateClubCommand>
{
    public UpdateClubCommandValidator()
    {
        RuleFor(c => c.ClubId).NotEmpty();
        ClubRules.ClubFields(this, c => c.Name, c => c.Description);
        RuleFor(c => c.SeatCapacity)
            .InclusiveBetween(Club.SeatCapacityMin, Club.SeatCapacityMax)
            .WithMessage(_ => ValidationMessages.ClubSeatCapacityRange)
            .OverridePropertyName("SeatCapacity");
        RuleFor(c => c.Category).IsInEnum().OverridePropertyName("Category");
        RuleFor(c => c.Schedule).MaximumLength(Club.ScheduleMaxLength).OverridePropertyName("Schedule");
    }
}

public class UpdateClubCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ISecurityAuditLog _auditLog;
    private readonly ICurrentTenant _tenant;

    public UpdateClubCommandHandler(IApplicationDbContext context, ISecurityAuditLog auditLog, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _auditLog = auditLog;
        _tenant = tenant;
    }

    public async Task Handle(UpdateClubCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);

        var club = await _context.Clubs.FirstOrDefaultAsync(c => c.SchoolId == schoolId && c.PublicId == request.ClubId, cancellationToken);
        Guard.Against.NotFound(request.ClubId, club);
        await _campusAccess.EnsureCampusAsync(club.CampusId, ModuleCode.AcademicSetup, AccessRight.Edit, cancellationToken);

        await ClubRules.EnsureNameFreeAsync(_context, club.CampusId, request.Name, club.Id, cancellationToken);

        var currentMembers = await _context.ClubMemberships.CountAsync(m => m.ClubId == club.Id, cancellationToken);
        if (request.SeatCapacity < currentMembers)
        {
            throw ClubRules.Invalid("SeatCapacity", ValidationMessages.ClubSeatsBelowRoster);
        }

        club.Update(request.Name, request.Description, request.Category, request.Schedule, request.SeatCapacity, currentMembers);
        club.AssignAdvisor(await ClubRules.ResolveAdvisorAsync(_context, schoolId, club.CampusId, request.FacultyAdvisorId, cancellationToken));
        club.RecordRosterChange();

        await _context.SaveChangesAsync(cancellationToken);

        await _auditLog.WriteAsync(
            SecurityAuditEventType.ClubChanged,
            SecurityAuditOutcome.Success,
            targetType: nameof(Club),
            targetId: club.Id.ToString(CultureInfo.InvariantCulture));
    }
}
