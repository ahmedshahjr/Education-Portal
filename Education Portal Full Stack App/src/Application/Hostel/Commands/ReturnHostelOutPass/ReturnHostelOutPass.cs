using Ardalis.GuardClauses;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Hostel.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Hostel.Commands.ReturnHostelOutPass;

/// <summary>
/// Closes an authorized out-pass when the boarder is back (EDP-72). Needs the Hostel module and the Edit right on the pass's campus.
/// </summary>
[Authorize(Module = ModuleCode.Hostel, Right = AccessRight.Edit)]
public record ReturnHostelOutPassCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    public Guid OutPassId { get; init; }
}

public class ReturnHostelOutPassCommandValidator : AbstractValidator<ReturnHostelOutPassCommand>
{
    public ReturnHostelOutPassCommandValidator()
    {
        RuleFor(c => c.OutPassId).NotEmpty();
    }
}

public class ReturnHostelOutPassCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly TimeProvider _time;

    public ReturnHostelOutPassCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, TimeProvider time)
    {
        _context = context;
        _tenant = tenant;
        _campusAccess = campusAccess;
        _time = time;
    }

    public async Task<Guid> Handle(ReturnHostelOutPassCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var pass = await _context.HostelOutPasses.FirstOrDefaultAsync(p => p.SchoolId == schoolId && p.PublicId == request.OutPassId, cancellationToken);
        Guard.Against.NotFound(request.OutPassId, pass);
        await _campusAccess.EnsureCampusAsync(pass.CampusId, ModuleCode.Hostel, AccessRight.Edit, cancellationToken);

        if (pass.Status != OutPassStatus.Authorized)
        {
            throw HostelRules.Invalid("OutPassId", ValidationMessages.HostelOutPassNotAuthorized);
        }

        pass.MarkReturned(_time.GetUtcNow());
        await _context.SaveChangesAsync(cancellationToken);
        return pass.PublicId;
    }
}
