using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.StudentAdmissions.Commands.UnmaskStudentIdentityNumber;

/// <summary>
/// Reveals the full identity number of a student of the current school (EDP-27). The student is named by <see cref="Id"/>, the
/// student's person public id. The school is the one the request's host resolves to, so another school's student is not
/// found (404, SEC-AUTHZ-04). Needs the Students module and the Unmask right.
/// The reveal is audited (FieldUnmasked) by the field encryptor before the value is returned. The number is never logged.
/// </summary>
[Authorize(Module = ModuleCode.Students, Right = AccessRight.Unmask)]
public record UnmaskStudentIdentityNumberCommand
{
    /// <summary>The student's person public id.</summary>
    public Guid Id { get; init; }
}

public class UnmaskStudentIdentityNumberCommandValidator : AbstractValidator<UnmaskStudentIdentityNumberCommand>
{
    public UnmaskStudentIdentityNumberCommandValidator()
    {
        RuleFor(c => c.Id).NotEmpty();
    }
}

public class UnmaskStudentIdentityNumberCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly IFieldEncryptor _encryptor;

    public UnmaskStudentIdentityNumberCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, IFieldEncryptor encryptor)
    {
        _context = context;
        _tenant = tenant;
        _encryptor = encryptor;
    }

    public async Task<string> Handle(UnmaskStudentIdentityNumberCommand request, CancellationToken cancellationToken)
    {
        var schoolId = _tenant.SchoolId;

        var cipher = await _context.StudentProfiles
            .AsNoTracking()
            .Where(s => s.SchoolId == schoolId && s.UserDetails.PublicId == request.Id)
            .Select(s => s.IdentityNumberEncrypted)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException(request.Id.ToString(), nameof(StudentProfile));

        // The encryptor writes the FieldUnmasked audit row first and returns the value only once that row is written (fail closed).
        return await _encryptor.DecryptAsync(cipher, nameof(StudentProfile), request.Id.ToString(), cancellationToken);
    }
}
