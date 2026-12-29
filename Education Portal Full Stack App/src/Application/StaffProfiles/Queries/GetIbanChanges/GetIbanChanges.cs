using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.StaffProfiles.Dtos;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.StaffProfiles.Queries.GetIbanChanges;

/// <summary>One staff member's bank account change requests, newest first, without the account numbers (EDP-52).</summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.View)]
public record GetIbanChangesQuery
{
    public Guid StaffId { get; init; }
}

public class GetIbanChangesQueryValidator : AbstractValidator<GetIbanChangesQuery>
{
    public GetIbanChangesQueryValidator()
    {
        RuleFor(q => q.StaffId).NotEmpty();
    }
}

public class GetIbanChangesQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;

    public GetIbanChangesQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess)
    {
        _context = context;
        _campusAccess = campusAccess;
    }

    public async Task<IReadOnlyList<IbanChangeDto>> Handle(GetIbanChangesQuery request, CancellationToken cancellationToken)
    {
        var profileId = await _context.StaffProfiles.ResolveIdAsync(request.StaffId, cancellationToken);
        var campusId = await _context.StaffProfiles.AsNoTracking().Where(s => s.Id == profileId).Select(s => s.CampusId).FirstAsync(cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.HrPayroll, AccessRight.View, cancellationToken);

        return await _context.StaffIbanChanges.AsNoTracking()
            .Where(c => c.StaffProfileId == profileId)
            .OrderByDescending(c => c.Created)
            .Select(c => new IbanChangeDto
            {
                Id = c.PublicId,
                IbanLast4 = c.IbanLast4,
                Status = c.Status,
                RequestedAt = c.Created,
                DecidedAt = c.DecidedAt,
            })
            .ToListAsync(cancellationToken);
    }
}
