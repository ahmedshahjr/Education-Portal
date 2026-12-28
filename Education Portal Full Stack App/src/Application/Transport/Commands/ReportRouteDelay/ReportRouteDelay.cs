using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Communication.Common;
using EducationPortal.Application.Transport.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Transport.Commands.ReportRouteDelay;

/// <summary>
/// Records a delay on a route and queues one notice to each guardian, with academic notices on, of the students who hold an open
/// seat on it. The notice names the route and the minutes, never a student. Needs the Transport module and the Create right.
/// </summary>
[Authorize(Module = ModuleCode.Transport, Right = AccessRight.Create)]
public record ReportRouteDelayCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    public Guid RouteId { get; init; }

    public int DelayMinutes { get; init; }

    public string? Reason { get; init; }
}

public class ReportRouteDelayCommandValidator : AbstractValidator<ReportRouteDelayCommand>
{
    public ReportRouteDelayCommandValidator()
    {
        RuleFor(d => d.RouteId).NotEmpty();
        RuleFor(d => d.DelayMinutes).InclusiveBetween(RouteDelay.MinDelayMinutes, RouteDelay.MaxDelayMinutes);
        RuleFor(d => d.Reason).MaximumLength(RouteDelay.ReasonMaxLength);
    }
}

public class ReportRouteDelayCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly ICurrentTenant _tenant;
    private readonly TimeProvider _time;

    public ReportRouteDelayCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, IIdentityService identityService, TimeProvider time)
    {
        _campusAccess = campusAccess;
        _context = context;
        _identityService = identityService;
        _tenant = tenant;
        _time = time;
    }

    /// <summary>Records the delay and queues the notices in one save. Returns the delay's public id.</summary>
    public async Task<Guid> Handle(ReportRouteDelayCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var route = await _context.TransportRoutes.FirstOrDefaultAsync(r => r.SchoolId == schoolId && r.PublicId == request.RouteId, cancellationToken);
        Guard.Against.NotFound(request.RouteId, route);
        await _campusAccess.EnsureCampusAsync(route.CampusId, ModuleCode.Transport, AccessRight.Create, cancellationToken);

        var now = _time.GetUtcNow();
        var delay = RouteDelay.Create(schoolId, route.CampusId, route.Id, request.DelayMinutes, request.Reason, now);
        _context.RouteDelays.Add(delay);

        var students = await _context.StudentTransportAllocations.AsNoTracking()
            .Where(a => a.SchoolId == schoolId && a.RouteId == route.Id && a.EndedOn == null)
            .Select(a => a.StudentUserDetailsId)
            .Distinct()
            .ToListAsync(cancellationToken);
        var guardians = (await GuardianMessages.GuardianLinksAsync(_context, schoolId, students, GuardianMessages.Notice.Academic, cancellationToken))
            .Select(l => l.GuardianUserDetailsId)
            .Distinct();

        var language = await (from s in _context.Schools.AsNoTracking()
                              join c in _context.Countries.AsNoTracking() on s.CountryId equals c.Id
                              where s.Id == schoolId
                              select c.DefaultLanguage).FirstOrDefaultAsync(cancellationToken);
        var (subject, body) = TransportDelayMessage.Render(language, route.Name, request.DelayMinutes);
        var sourceKey = $"route-delay:{delay.PublicId:N}";

        foreach (var guardian in guardians)
        {
            await GuardianMessages.QueueForGuardianAsync(_context, _identityService, schoolId, guardian, subject, body, sourceKey, now, cancellationToken, route.CampusId);
        }

        await _context.SaveChangesAsync(cancellationToken);

        return delay.PublicId;
    }
}
