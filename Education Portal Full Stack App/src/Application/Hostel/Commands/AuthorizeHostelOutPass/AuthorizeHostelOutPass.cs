using Ardalis.GuardClauses;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Hostel.Common;
using EducationPortal.Application.Localization.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Hostel.Commands.AuthorizeHostelOutPass;

/// <summary>
/// Authorizes a requested out-pass once the guardian's consent is recorded (EDP-72, EDP-89). The guardian is checked again at this moment
/// (fail closed), the consent and the staff member who recorded it are stored, and the guardian gets an in-app notice in the school's
/// language. Needs the Hostel module and the Edit right on the pass's campus.
/// </summary>
[Authorize(Module = ModuleCode.Hostel, Right = AccessRight.Edit)]
public record AuthorizeHostelOutPassCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    public Guid OutPassId { get; init; }

    /// <summary>The guardian has consented, in person or by a recorded means. Must be true.</summary>
    public bool ConsentGiven { get; init; }
}

public class AuthorizeHostelOutPassCommandValidator : AbstractValidator<AuthorizeHostelOutPassCommand>
{
    public AuthorizeHostelOutPassCommandValidator()
    {
        RuleFor(c => c.OutPassId).NotEmpty();
        RuleFor(c => c.ConsentGiven).Equal(true).WithMessage(_ => ValidationMessages.HostelOutPassConsentRequired);
    }
}

public class AuthorizeHostelOutPassCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly IUser _user;
    private readonly IIdentityService _identity;
    private readonly ITenantLocaleSettings _locale;
    private readonly TimeProvider _time;
    private readonly ISecurityAuditLog _auditLog;

    public AuthorizeHostelOutPassCommandHandler(
        IApplicationDbContext context,
        ICurrentTenant tenant,
        ICampusAccess campusAccess,
        IUser user,
        IIdentityService identity,
        ITenantLocaleSettings locale,
        TimeProvider time,
        ISecurityAuditLog auditLog)
    {
        _auditLog = auditLog;
        _context = context;
        _tenant = tenant;
        _campusAccess = campusAccess;
        _user = user;
        _identity = identity;
        _locale = locale;
        _time = time;
    }

    public async Task<Guid> Handle(AuthorizeHostelOutPassCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var pass = await _context.HostelOutPasses.FirstOrDefaultAsync(p => p.SchoolId == schoolId && p.PublicId == request.OutPassId, cancellationToken);
        Guard.Against.NotFound(request.OutPassId, pass);
        await _campusAccess.EnsureCampusAsync(pass.CampusId, ModuleCode.Hostel, AccessRight.Edit, cancellationToken);

        if (pass.Status != OutPassStatus.Requested)
        {
            throw HostelRules.Invalid("OutPassId", ValidationMessages.HostelOutPassNotRequested);
        }

        await HostelOutPassGuards.EnsureGuardianMayCollectAsync(
            _context, _auditLog, schoolId, pass.StudentUserDetailsId, pass.GuardianUserDetailsId, nameof(HostelOutPass), pass.PublicId, cancellationToken);

        var recordedBy = _user.Id ?? throw new ForbiddenAccessException();
        var now = _time.GetUtcNow();
        pass.Authorize(now, recordedBy);

        var guardianAccount = await _identity.FindAccountIdOfPersonAsync(schoolId, pass.GuardianUserDetailsId);
        if (guardianAccount is not null)
        {
            var locale = await _locale.GetAsync(cancellationToken);
            var (subject, body) = HostelOutPassMessage.Render(locale.DefaultLanguage);
            _context.OutboxMessages.Add(OutboxMessage.Queue(
                schoolId, guardianAccount, OutboxChannel.InApp, subject, body, $"hostel-outpass:{pass.PublicId}:authorized", now));
        }

        await _context.SaveChangesAsync(cancellationToken);
        return pass.PublicId;
    }
}
