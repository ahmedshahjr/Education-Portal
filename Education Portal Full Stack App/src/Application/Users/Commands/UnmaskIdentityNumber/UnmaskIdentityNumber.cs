using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Users.Commands.UnmaskIdentityNumber;

/// <summary>
/// Reveals the full identity number of a person of the current school (EDP-27). The person is named by <see cref="Id"/>, the
/// public id from the route. The school is the one the request's host resolves to, so another school's person is not
/// found (SEC-AUTHZ-03). Needs the Staff module and the Unmask right; administrators keep their access.
/// The reveal is audited (FieldUnmasked) by the field encryptor before the value is returned. The number is never logged.
/// </summary>
[Authorize(Module = ModuleCode.Staff, Right = AccessRight.Unmask)]
public record UnmaskIdentityNumberCommand
{
    /// <summary>The person's public id.</summary>
    public Guid Id { get; init; }
}

public class UnmaskIdentityNumberCommandValidator : AbstractValidator<UnmaskIdentityNumberCommand>
{
    public UnmaskIdentityNumberCommandValidator()
    {
        RuleFor(c => c.Id).NotEmpty();
    }
}

public class UnmaskIdentityNumberCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly IFieldEncryptor _encryptor;

    public UnmaskIdentityNumberCommandHandler(IApplicationDbContext context, IFieldEncryptor encryptor)
    {
        _context = context;
        _encryptor = encryptor;
    }

    public async Task<string> Handle(UnmaskIdentityNumberCommand request, CancellationToken cancellationToken)
    {
        // The tenant filter hides another school's people, so they are not found here (404).
        var personId = await _context.UserDetails.ResolveIdAsync(request.Id, cancellationToken);

        var cipher = await _context.UserDetails
            .AsNoTracking()
            .Where(u => u.Id == personId)
            .Select(u => u.IdentityNumberEncrypted)
            .SingleAsync(cancellationToken);

        if (cipher is null)
        {
            throw new IdentityNumberNotRecordedException();
        }

        // The encryptor writes the FieldUnmasked audit row first and returns the value only once that row is written (fail closed).
        return await _encryptor.DecryptAsync(cipher, nameof(UserDetails), request.Id.ToString(), cancellationToken);
    }
}
