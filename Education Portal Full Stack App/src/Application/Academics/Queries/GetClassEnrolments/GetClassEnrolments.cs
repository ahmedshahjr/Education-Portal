using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Academics.Queries.GetClassEnrolments;

/// <summary>The students enrolled in one class offering, with the status of each enrolment (EDP-38 promotion screen).</summary>
[Authorize(Module = ModuleCode.AcademicSetup, Right = AccessRight.View)]
[Authorize(Module = ModuleCode.Exams, Right = AccessRight.View)]
public record GetClassEnrolmentsQuery
{
    public Guid ClassOfferingId { get; init; }
}

public record ClassEnrolmentDto
{
    public Guid StudentId { get; init; }

    public string FirstName { get; init; } = string.Empty;

    public string LastName { get; init; } = string.Empty;

    public EnrolmentStatus Status { get; init; }
}

public class GetClassEnrolmentsQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;

    public GetClassEnrolmentsQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess)
    {
        _context = context;
        _campusAccess = campusAccess;
    }

    public async Task<IReadOnlyList<ClassEnrolmentDto>> Handle(GetClassEnrolmentsQuery request, CancellationToken cancellationToken)
    {
        var classOfferingId = await _context.ClassOfferings.ResolveIdAsync(request.ClassOfferingId, cancellationToken);
        var campusId = await _context.ClassOfferings.Where(o => o.Id == classOfferingId).Select(o => o.CampusId).SingleAsync(cancellationToken);

        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.Exams, AccessRight.View, cancellationToken);

        return await (
            from e in _context.Enrolments
            join u in _context.UserDetails on e.StudentUserDetailsId equals u.Id
            where e.ClassOfferingId == classOfferingId
            orderby u.FirstName, u.LastName
            select new ClassEnrolmentDto
            {
                StudentId = u.PublicId,
                FirstName = u.FirstName,
                LastName = u.LastName,
                Status = e.Status,
            }).ToListAsync(cancellationToken);
    }
}
