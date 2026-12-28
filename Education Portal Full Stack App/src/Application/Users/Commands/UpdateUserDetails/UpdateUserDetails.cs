using System.Globalization;
using System.Text.Json;
using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Identity;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.SchoolRoles.Common;
using EducationPortal.Application.Users.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Users.Commands.UpdateUserDetails;

/// <summary>
/// Changes a person of the current school. The person is named by <see cref="Id"/> (the public id from the route). The school
/// is the one the request's host resolves to, so another school's person is not found (SEC-AUTHZ-03). Needs the Staff module.
/// Only a school administrator changes a person; the Principal may also change a verified identity number, with a reason
/// (EDP-27). A verified number is read-only for everyone else, who get 409. Audited (SEC-LOG-03) with the person's id only,
/// and an override also with its reason and the masked values, never the number.
/// </summary>
[Authorize(Module = ModuleCode.Staff)]
public record UpdateUserDetailsCommand : UserDetailsFields
{
    /// <summary>The longest reason of an identity number override.</summary>
    public const int IdentityOverrideReasonMaxLength = 500;

    /// <summary>The person's public id.</summary>
    public Guid Id { get; init; }

    /// <summary>
    /// Removes the stored identity document. Wins over any document or number sent with it. Without it, an omitted
    /// document and number leave the stored ones unchanged, since the number is never returned to the client.
    /// </summary>
    public bool ClearIdentityDocument { get; init; }

    /// <summary>
    /// The reason for changing or removing a verified identity number. Required then, for an administrator or the Principal
    /// (EDP-27). Recorded in the audit trail.
    /// </summary>
    public string? IdentityOverrideReason { get; init; }
}

public class UpdateUserDetailsCommandValidator : UserDetailsFieldsValidator<UpdateUserDetailsCommand>
{
    public UpdateUserDetailsCommandValidator()
    {
        RuleFor(c => c.Id).NotEmpty();
        RuleFor(c => c.IdentityOverrideReason).MaximumLength(UpdateUserDetailsCommand.IdentityOverrideReasonMaxLength);
    }
}

public class UpdateUserDetailsCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ISecurityAuditLog _auditLog;
    private readonly ICurrentTenant _tenant;
    private readonly IUser _user;
    private readonly IFieldEncryptor _encryptor;

    public UpdateUserDetailsCommandHandler(
        IApplicationDbContext context,
        ISecurityAuditLog auditLog,
        ICurrentTenant tenant,
        IUser user,
        IFieldEncryptor encryptor)
    {
        _context = context;
        _auditLog = auditLog;
        _tenant = tenant;
        _user = user;
        _encryptor = encryptor;
    }

    public async Task Handle(UpdateUserDetailsCommand request, CancellationToken cancellationToken)
    {
        var schoolId = _tenant.SchoolId;
        var isAdministrator = _user.Roles?.Contains(Roles.Administrator) ?? false;

        // The tenant filter hides another school's people, so they are not found here.
        var person = await _context.UserDetails.FirstOrDefaultAsync(u => u.PublicId == request.Id, cancellationToken);
        Guard.Against.NotFound(request.Id, person);
        var profile = await _context.StudentProfiles.FirstOrDefaultAsync(s => s.UserDetailsId == person.Id, cancellationToken);

        var changesIdentity = request.ClearIdentityDocument || !string.IsNullOrWhiteSpace(request.IdentityNumber);
        var verified = person.IsIdentityNumberVerified || (profile?.IsIdentityNumberVerified ?? false);
        var overridesVerified = verified && changesIdentity;

        if (overridesVerified)
        {
            var isPrincipal = !isAdministrator && await PrincipalRole.HeldByAsync(_context, schoolId, _user.Id, cancellationToken);
            if (!isAdministrator && !isPrincipal)
            {
                throw new IdentityNumberVerifiedException();
            }

            if (string.IsNullOrWhiteSpace(request.IdentityOverrideReason))
            {
                throw CalendarRules.Invalid(nameof(UpdateUserDetailsCommand.IdentityOverrideReason), ValidationMessages.IdentityOverrideReasonRequired);
            }
        }
        else if (!isAdministrator)
        {
            throw new ForbiddenAccessException();
        }

        var oldMasked = person.IdentityNumberMasked;
        string? newMasked = null;

        person.Update(request.FirstName, request.MiddleName, request.LastName, request.UserType, request.Phone);

        if (request.ClearIdentityDocument)
        {
            person.ClearIdentityDocument();
            profile?.ClearIdentityDocument();
        }
        else
        {
            var identity = await IdentityDocumentChecks.CheckAsync(
                _context, schoolId, request.IdentityDocument, request.IdentityNumber, nameof(UpdateUserDetailsCommand.IdentityNumber), cancellationToken);
            if (identity is { } checkedIdentity)
            {
                newMasked = IdentityNumberMask.Mask(checkedIdentity.Number);
                person.RecordIdentityDocument(
                    checkedIdentity.Type,
                    await _encryptor.EncryptAsync(checkedIdentity.Number, cancellationToken),
                    newMasked);

                // A student's number is kept on the admission form too, so the two copies change together.
                profile?.RecordIdentityDocument(
                    checkedIdentity.Type,
                    await _encryptor.EncryptAsync(checkedIdentity.Number, cancellationToken),
                    newMasked);
            }
        }

        await _context.SaveChangesAsync(cancellationToken);

        var personId = person.Id.ToString(CultureInfo.InvariantCulture);
        await _auditLog.WriteAsync(
            SecurityAuditEventType.UserDetailsUpdated,
            SecurityAuditOutcome.Success,
            targetType: nameof(UserDetails),
            targetId: personId);

        if (overridesVerified)
        {
            // The reason and the masked values only; the number itself is never written to the audit trail (EDP-27).
            var details = JsonSerializer.Serialize(new IdentityOverrideAuditDetails(
                request.IdentityOverrideReason!.Trim(),
                oldMasked,
                request.ClearIdentityDocument ? null : newMasked));

            await _auditLog.WriteAsync(
                SecurityAuditEventType.IdentityNumberOverridden,
                SecurityAuditOutcome.Success,
                targetType: nameof(UserDetails),
                targetId: personId,
                details: details);
        }
    }

    /// <summary>The audit details of an identity number override. Masked values only (EDP-27).</summary>
    private sealed record IdentityOverrideAuditDetails(string Reason, string? OldMasked, string? NewMasked);
}
