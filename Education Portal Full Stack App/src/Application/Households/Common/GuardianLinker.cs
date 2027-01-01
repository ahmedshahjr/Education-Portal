using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Households.Common;

/// <summary>A newly admitted child and the guardian named on the admission.</summary>
public sealed record AdmittedChild(int StudentUserDetailsId, string LastName, string GuardianName, string GuardianPhone);

/// <summary>
/// Gives newly admitted children their guardian (EDP-31, EDP-32). The parent of the school with the same phone is used;
/// with none, a parent record is made from the admission; with several, staff choose by hand. The authority flags stay off
/// until staff set them. Call it inside the admission's transaction, after the students are saved.
/// </summary>
public sealed class GuardianLinker
{
    private readonly IApplicationDbContext _context;
    private readonly GuardianPhoneKeys _phoneKeys;

    public GuardianLinker(IApplicationDbContext context, GuardianPhoneKeys phoneKeys)
    {
        _context = context;
        _phoneKeys = phoneKeys;
    }

    public async Task LinkAsync(int schoolId, int campusId, IReadOnlyCollection<AdmittedChild> children, CancellationToken cancellationToken)
    {
        var keyOf = await _phoneKeys.ForCurrentSchoolAsync(cancellationToken);
        var parents = (await _context.UserDetails
                .Where(u => u.UserType == UserType.Parent && u.Phone != null)
                .Select(u => new { u.Id, u.Phone })
                .ToListAsync(cancellationToken))
            .ToLookup(u => keyOf(u.Phone!), u => u.Id);

        foreach (var family in children.GroupBy(c => keyOf(c.GuardianPhone)))
        {
            var matches = parents[family.Key].ToList();
            if (matches.Count > 1)
            {
                continue;
            }

            var parentId = matches is [var existing] ? existing : await CreateParentAsync(schoolId, family.First(), cancellationToken);

            var onCampus = await _context.UserCampuses.AnyAsync(c => c.UserDetailsId == parentId && c.CampusId == campusId, cancellationToken);
            if (!onCampus)
            {
                _context.UserCampuses.Add(UserCampus.Create(schoolId, parentId, campusId));
            }

            foreach (var child in family)
            {
                _context.ParentStudents.Add(ParentStudent.Create(schoolId, parentId, child.StudentUserDetailsId));
            }
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    private async Task<int> CreateParentAsync(int schoolId, AdmittedChild child, CancellationToken cancellationToken)
    {
        // "Ahmed Ali Khan" is first name "Ahmed", last name "Ali Khan". A single name takes the child's family name.
        var names = child.GuardianName.Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var parent = UserDetails.Create(
            schoolId,
            Shorten(names[0]),
            null,
            Shorten(names.Length > 1 ? names[1] : child.LastName),
            UserType.Parent,
            child.GuardianPhone);
        _context.UserDetails.Add(parent);
        await _context.SaveChangesAsync(cancellationToken);
        return parent.Id;
    }

    private static string Shorten(string name) => name.Length <= UserDetails.NameMaxLength ? name : name[..UserDetails.NameMaxLength];
}
