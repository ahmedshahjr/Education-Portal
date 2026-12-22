using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Entities;
using FluentValidation.Results;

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
    public static async Task EnsureNameFreeAsync(IApplicationDbContext context, int campusId, string name, CancellationToken cancellationToken)
    {
        var trimmed = name.Trim();
        if (await context.Clubs.AnyAsync(c => c.CampusId == campusId && c.Name == trimmed, cancellationToken))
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
}
