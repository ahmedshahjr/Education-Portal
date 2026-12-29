using EducationPortal.Application.Common.Interfaces;

namespace EducationPortal.Application.Exams.Common;

/// <summary>The names of the people behind sign-in accounts. An account without a person, such as an administrator's, is left out.</summary>
public class AccountNameReader
{
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;

    public AccountNameReader(IApplicationDbContext context, IIdentityService identityService)
    {
        _context = context;
        _identityService = identityService;
    }

    public async Task<Dictionary<string, string>> ReadAsync(IReadOnlyCollection<string> accountIds, CancellationToken cancellationToken)
    {
        var personByAccount = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var accountId in accountIds)
        {
            if (await _identityService.FindPersonIdOfAccountAsync(accountId) is { } personId)
            {
                personByAccount[accountId] = personId;
            }
        }

        var personIds = personByAccount.Values.Distinct().ToList();
        var names = await _context.UserDetails.AsNoTracking()
            .Where(u => personIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.FirstName + " " + u.LastName, cancellationToken);
        return personByAccount.Where(p => names.ContainsKey(p.Value)).ToDictionary(p => p.Key, p => names[p.Value], StringComparer.Ordinal);
    }
}
