using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.ValueObjects;

namespace EducationPortal.Application.Households.Common;

/// <summary>
/// Gives the key two guardian phone numbers are matched by, in the school's country (EDP-31). The country's calling code is
/// read once per request, so <c>0300 1234567</c> and <c>+92 300 1234567</c> match in a school in Pakistan. The school is the
/// current tenant, so a phone of another school's family never shares its key (SEC-AUTHZ-03).
/// </summary>
public sealed class GuardianPhoneKeys
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public GuardianPhoneKeys(IApplicationDbContext context, ICurrentTenant tenant)
    {
        _context = context;
        _tenant = tenant;
    }

    /// <summary>A function that gives the match key of a phone number in the current school.</summary>
    public async Task<Func<string, string>> ForCurrentSchoolAsync(CancellationToken cancellationToken)
    {
        var schoolId = _tenant.SchoolId;
        var callingCode = await (
                from school in _context.Schools
                join country in _context.Countries on school.CountryId equals country.Id
                where school.Id == schoolId
                select country.PhoneCode)
            .FirstOrDefaultAsync(cancellationToken);

        return phone => ContactRules.MatchKey(phone, callingCode);
    }
}
