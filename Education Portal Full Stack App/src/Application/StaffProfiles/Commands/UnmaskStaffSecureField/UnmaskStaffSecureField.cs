using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.StaffProfiles.Commands.UnmaskStaffSecureField;

/// <summary>
/// Reveals a staff member's regional staff id or bank account (EDP-52). Needs the HR &amp; Payroll module and the Unmask right
/// on the member's campus. The field encryptor audits the reveal (FieldUnmasked) before the value is returned.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.Unmask)]
public record UnmaskStaffSecureFieldCommand
{
    public Guid Id { get; init; }

    public StaffSecureField Field { get; init; }
}

public class UnmaskStaffSecureFieldCommandValidator : AbstractValidator<UnmaskStaffSecureFieldCommand>
{
    public UnmaskStaffSecureFieldCommandValidator()
    {
        RuleFor(c => c.Id).NotEmpty();
        RuleFor(c => c.Field).IsInEnum();
    }
}

public class UnmaskStaffSecureFieldCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly IFieldEncryptor _encryptor;

    public UnmaskStaffSecureFieldCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, IFieldEncryptor encryptor)
    {
        _context = context;
        _campusAccess = campusAccess;
        _encryptor = encryptor;
    }

    public async Task<string> Handle(UnmaskStaffSecureFieldCommand request, CancellationToken cancellationToken)
    {
        var profileId = await _context.StaffProfiles.ResolveIdAsync(request.Id, cancellationToken);
        var profile = await _context.StaffProfiles.AsNoTracking().FirstAsync(s => s.Id == profileId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(profile.CampusId, ModuleCode.HrPayroll, AccessRight.Unmask, cancellationToken);

        var stored = request.Field == StaffSecureField.Iban ? profile.IbanEncrypted : profile.RegionalStaffIdEncrypted;
        return stored is null
            ? string.Empty
            : await _encryptor.DecryptAsync(stored, nameof(StaffProfile), request.Id.ToString(), cancellationToken);
    }
}
