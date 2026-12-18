using System.Text.RegularExpressions;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.StaffProfiles.Commands.SetStaffSecureDetails;

/// <summary>
/// Sets a staff member's regional staff id and bank account (IBAN) (EDP-52). Both are encrypted before they are stored,
/// the IBAN also gets a blind index so the same account cannot be given to two staff members of one school, and only the
/// last four characters of each are ever returned. Needs the HR &amp; Payroll module and the Edit right on the member's campus.
/// Each change is recorded in the security audit log, without the values.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.Edit)]
public record SetStaffSecureDetailsCommand
{
    /// <summary>The staff profile being changed.</summary>
    public Guid Id { get; init; }

    /// <summary>The regional staff id. Null leaves it unchanged.</summary>
    public string? RegionalStaffId { get; init; }

    /// <summary>The bank account. Null leaves it unchanged. Spaces are allowed and removed.</summary>
    public string? Iban { get; init; }
}

public class SetStaffSecureDetailsCommandValidator : AbstractValidator<SetStaffSecureDetailsCommand>
{
    private static readonly Regex RegionalIdPattern = new("^[A-Za-z0-9-]+$", RegexOptions.CultureInvariant);

    public SetStaffSecureDetailsCommandValidator()
    {
        RuleFor(c => c.Id).NotEmpty();
        RuleFor(c => c.RegionalStaffId)
            .Must(id => id is not null && id.Trim().Length is > 0 and <= StaffProfile.RegionalStaffIdMaxLength && RegionalIdPattern.IsMatch(id.Trim()))
            .WithMessage(_ => ValidationMessages.StaffRegionalStaffIdInvalid)
            .When(c => c.RegionalStaffId is not null);
        RuleFor(c => c.Iban)
            .Must(iban => iban is not null && IbanRules.IsValid(iban))
            .WithMessage(_ => ValidationMessages.StaffIbanInvalid)
            .When(c => c.Iban is not null);
    }
}

public class SetStaffSecureDetailsCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly IFieldEncryptor _encryptor;
    private readonly IBlindIndexHasher _blindIndex;
    private readonly ISecurityAuditLog _auditLog;

    public SetStaffSecureDetailsCommandHandler(
        IApplicationDbContext context,
        ICampusAccess campusAccess,
        IFieldEncryptor encryptor,
        IBlindIndexHasher blindIndex,
        ISecurityAuditLog auditLog)
    {
        _context = context;
        _campusAccess = campusAccess;
        _encryptor = encryptor;
        _blindIndex = blindIndex;
        _auditLog = auditLog;
    }

    public async Task Handle(SetStaffSecureDetailsCommand request, CancellationToken cancellationToken)
    {
        var profileId = await _context.StaffProfiles.ResolveIdAsync(request.Id, cancellationToken);
        var profile = await _context.StaffProfiles.FirstAsync(s => s.Id == profileId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(profile.CampusId, ModuleCode.HrPayroll, AccessRight.Edit, cancellationToken);

        if (request.RegionalStaffId is not null)
        {
            var id = request.RegionalStaffId.Trim();
            var encrypted = await _encryptor.EncryptAsync(id, cancellationToken);
            profile.SetRegionalStaffId(encrypted, Last4(id));
        }

        if (request.Iban is not null)
        {
            var iban = IbanRules.Normalize(request.Iban);
            var index = await _blindIndex.HashAsync(iban, cancellationToken);
            var inUse = await _context.StaffProfiles.AnyAsync(
                s => s.IbanBlindIndex == index && s.Id != profile.Id, cancellationToken);
            if (inUse)
            {
                throw new EducationPortal.Application.Common.Exceptions.ValidationException(
                    [new ValidationFailure(nameof(request.Iban), ValidationMessages.StaffIbanInUse)]);
            }

            var encrypted = await _encryptor.EncryptAsync(iban, cancellationToken);
            profile.SetIban(encrypted, Last4(iban), index);
        }

        await _context.SaveChangesAsync(cancellationToken);
        await _auditLog.WriteAsync(
            SecurityAuditEventType.StaffSecureDetailsChanged,
            SecurityAuditOutcome.Success,
            targetType: nameof(StaffProfile),
            targetId: request.Id.ToString());
    }

    private static string Last4(string value) => value[^Math.Min(4, value.Length)..];
}
