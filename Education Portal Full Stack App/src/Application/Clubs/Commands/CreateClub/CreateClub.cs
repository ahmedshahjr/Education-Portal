using EducationPortal.Application.Clubs.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using System.Globalization;

namespace EducationPortal.Application.Clubs.Commands.CreateClub;

/// <summary>Adds a club to a campus of the school. Names are unique within a campus. Needs the Academic setup module. Audited (SEC-LOG-03).</summary>
[Authorize(Module = ModuleCode.AcademicSetup, Right = AccessRight.Create)]
[Authorize(Module = ModuleCode.Clubs)]
public record CreateClubCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    public Guid CampusId { get; init; }

    public string Name { get; init; } = string.Empty;

    public string? Description { get; init; }

    /// <summary>The number of seats. A hard limit on the roster (EDP-62).</summary>
    public int SeatCapacity { get; init; }

    public ClubCategory Category { get; init; } = ClubCategory.Other;

    /// <summary>When the club meets, as free text. Optional.</summary>
    public string? Schedule { get; init; }

    /// <summary>The faculty advisor's person id, a staff member of the campus. Optional.</summary>
    public Guid? FacultyAdvisorId { get; init; }
}

public class CreateClubCommandValidator : AbstractValidator<CreateClubCommand>
{
    public CreateClubCommandValidator()
    {
        RuleFor(c => c.CampusId).NotEmpty();
        ClubRules.ClubFields(this, c => c.Name, c => c.Description);
        RuleFor(c => c.SeatCapacity)
            .InclusiveBetween(Club.SeatCapacityMin, Club.SeatCapacityMax)
            .WithMessage(_ => ValidationMessages.ClubSeatCapacityRange)
            .OverridePropertyName("SeatCapacity");
        RuleFor(c => c.Category).IsInEnum().OverridePropertyName("Category");
        RuleFor(c => c.Schedule).MaximumLength(Club.ScheduleMaxLength).OverridePropertyName("Schedule");
    }
}

public class CreateClubCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ISecurityAuditLog _auditLog;
    private readonly ICurrentTenant _tenant;

    public CreateClubCommandHandler(IApplicationDbContext context, ISecurityAuditLog auditLog, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _auditLog = auditLog;
        _tenant = tenant;
    }

    public async Task<Guid> Handle(CreateClubCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var campusId = await _context.Campuses.Where(c => c.SchoolId == schoolId).ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.AcademicSetup, AccessRight.Create, cancellationToken);

        await ClubRules.EnsureNameFreeAsync(_context, campusId, request.Name, null, cancellationToken);

        var advisorId = await ClubRules.ResolveAdvisorAsync(_context, schoolId, campusId, request.FacultyAdvisorId, cancellationToken);

        var club = Club.Create(schoolId, campusId, request.Name, request.Description, request.SeatCapacity, request.Category, request.Schedule);
        club.AssignAdvisor(advisorId);
        _context.Clubs.Add(club);
        await _context.SaveChangesAsync(cancellationToken);

        await _auditLog.WriteAsync(
            SecurityAuditEventType.ClubChanged,
            SecurityAuditOutcome.Success,
            targetType: nameof(Club),
            targetId: club.Id.ToString(CultureInfo.InvariantCulture));

        return club.PublicId;
    }
}
