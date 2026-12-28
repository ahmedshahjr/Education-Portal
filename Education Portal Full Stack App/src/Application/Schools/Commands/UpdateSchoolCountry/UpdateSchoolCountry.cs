using System.Globalization;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.CountryPacks;
using EducationPortal.Domain.Constants;

namespace EducationPortal.Application.Schools.Commands.UpdateSchoolCountry;

/// <summary>
/// Assigns a school to a country, which decides the languages, time zone and currency it uses, or to none (English
/// only, UTC). A master-tenant use case, so the school id may come from the route (SEC-AUTHZ-04, SEC-AUTHZ-07).
/// Audited (SEC-LOG-03).
/// </summary>
[Authorize(Roles = Roles.Administrator, MasterTenant = true)]
public record UpdateSchoolCountryCommand
{
    /// <summary>The school's public id (ENG-ID-02).</summary>
    public Guid SchoolId { get; init; }

    /// <summary>The country, or <c>null</c> for the platform defaults.</summary>
    public Guid? CountryId { get; init; }
}

public class UpdateSchoolCountryCommandValidator : AbstractValidator<UpdateSchoolCountryCommand>
{
    public UpdateSchoolCountryCommandValidator(IApplicationDbContext context)
    {
        RuleFor(c => c.SchoolId).NotEmpty();

        RuleFor(c => c.CountryId)
            .MustAsync(async (countryId, cancellationToken) => await context.Countries.AnyAsync(c => c.PublicId == countryId, cancellationToken))
            .When(c => c.CountryId is not null)
            .WithMessage(_ => ValidationMessages.CountryNotFound);
    }
}

public class UpdateSchoolCountryCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ISecurityAuditLog _auditLog;
    private readonly ISchoolCountryPackStore _packs;

    public UpdateSchoolCountryCommandHandler(IApplicationDbContext context, ISecurityAuditLog auditLog, ISchoolCountryPackStore packs)
    {
        _context = context;
        _auditLog = auditLog;
        _packs = packs;
    }

    public async Task Handle(UpdateSchoolCountryCommand request, CancellationToken cancellationToken)
    {
        var school = await _context.Schools.FirstOrDefaultAsync(s => s.PublicId == request.SchoolId, cancellationToken);
        Guard.Against.NotFound(request.SchoolId, school);

        int? countryId = request.CountryId is { } countryPublicId
            ? await _context.Countries.ResolveIdAsync(countryPublicId, cancellationToken)
            : null;

        school.AssignCountry(countryId);
        await CountryPackBinder.BindAsync(_context, school, countryId, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        _packs.Invalidate(school.Id);

        await _auditLog.WriteAsync(
            SecurityAuditEventType.SchoolCountryChanged,
            SecurityAuditOutcome.Success,
            targetType: nameof(School),
            targetId: school.Id.ToString(CultureInfo.InvariantCulture));
    }
}
