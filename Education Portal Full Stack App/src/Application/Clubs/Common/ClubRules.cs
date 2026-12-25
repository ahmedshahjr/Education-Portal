using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Entities;
using FluentValidation.Results;
using Ardalis.GuardClauses;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Clubs.Common;

/// <summary>Rules shared by the club commands (EDP-62).</summary>
public static class ClubRules
{
    public static void ClubFields<T>(AbstractValidator<T> validator, Func<T, string> name, Func<T, string?> description)
    {
        validator.RuleFor(c => name(c)).NotEmpty().MaximumLength(Club.NameMaxLength).OverridePropertyName("Name");
        validator.RuleFor(c => description(c)).MaximumLength(Club.DescriptionMaxLength).OverridePropertyName("Description");
    }

    public static EducationPortal.Application.Common.Exceptions.ValidationException Invalid(string property, string message) =>
        new([new ValidationFailure(property, message)]);

    /// <summary>Throws a validation error when the campus already has another club with the name.</summary>
    public static async Task EnsureNameFreeAsync(IApplicationDbContext context, int campusId, string name, int? exceptClubId, CancellationToken cancellationToken)
    {
        var trimmed = name.Trim();
        if (await context.Clubs.AnyAsync(c => c.CampusId == campusId && c.Name == trimmed && c.Id != exceptClubId, cancellationToken))
        {
            throw Invalid("Name", ValidationMessages.ClubNameTaken);
        }
    }

    /// <summary>A student joins a club only from a campus the student is assigned to (<c>UserCampuses</c>).</summary>
    public static async Task EnsureStudentOnCampusAsync(IApplicationDbContext context, int userDetailsId, int campusId, CancellationToken cancellationToken)
    {
        if (!await context.UserCampuses.AnyAsync(uc => uc.UserDetailsId == userDetailsId && uc.CampusId == campusId, cancellationToken))
        {
            throw Invalid("StudentId", ValidationMessages.StudentNotOnClubCampus);
        }
    }

    /// <summary>The advisor's person id for a club projection (null when the club has no advisor).</summary>
    public static Guid? AdvisorPublicIdOf(IApplicationDbContext context, Club club) =>
        context.StaffProfiles.Where(s => s.Id == club.FacultyAdvisorStaffProfileId).Select(s => (Guid?)s.PublicId).FirstOrDefault();

    /// <summary>The advisor's full name for a club projection (null when the club has no advisor).</summary>
    public static string? AdvisorNameOf(IApplicationDbContext context, Club club) =>
        context.StaffProfiles
            .Where(s => s.Id == club.FacultyAdvisorStaffProfileId)
            .Join(context.UserDetails, s => s.UserDetailsId, u => u.Id, (s, u) => u.FirstName + " " + u.LastName)
            .FirstOrDefault();

    /// <summary>Resolves an optional faculty advisor: a staff member of the campus, named by the staff profile's public id (EDP-62). Null leaves the club without one.</summary>
    public static async Task<int?> ResolveAdvisorAsync(IApplicationDbContext context, int schoolId, int campusId, Guid? advisorPublicId, CancellationToken cancellationToken)
    {
        if (advisorPublicId is not { } publicId)
        {
            return null;
        }

        var staff = await context.StaffProfiles.FirstOrDefaultAsync(s => s.SchoolId == schoolId && s.PublicId == publicId, cancellationToken);
        Guard.Against.NotFound(publicId, staff);
        if (staff.CampusId != campusId)
        {
            throw Invalid("FacultyAdvisorId", ValidationMessages.ClubAdvisorNotOnCampus);
        }

        return staff.Id;
    }
}
