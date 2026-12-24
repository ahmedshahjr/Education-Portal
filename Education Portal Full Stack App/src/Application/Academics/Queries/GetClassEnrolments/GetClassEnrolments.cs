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
    /// <summary>The enrolment's public id, used to set its roll number.</summary>
    public Guid EnrolmentId { get; init; }

    public Guid StudentId { get; init; }

    /// <summary>The student's roll number in this class, or <c>null</c> when none is given.</summary>
    public string? RollNumber { get; init; }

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
                EnrolmentId = e.PublicId,
                RollNumber = e.RollNumber,
                StudentId = u.PublicId,
                FirstName = u.FirstName,
                LastName = u.LastName,
                Status = e.Status,
            }).ToListAsync(cancellationToken);
    }
}
