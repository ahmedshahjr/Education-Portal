using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Domain.Enums;
using EducationPortal.Domain.ValueObjects;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Common.Identity;

/// <summary>
/// The checks every national identity number goes through before it is stored. The document must be one the school's country pack asks for, its number must have that document's format,
/// and a document whose format is not confirmed yet is refused (no guessing). Used by student admission and by the
/// people of a school.
/// </summary>
public static class IdentityDocumentChecks
{
    /// <summary>
    /// Returns the checked document and its trimmed number, or <c>null</c> when no document is given. Refuses with a
    /// validation error on <paramref name="propertyName"/> when a check fails.
    /// </summary>
    public static async Task<(IdentityDocumentType Type, string Number)?> CheckAsync(
        IApplicationDbContext context,
        int schoolId,
        IdentityDocumentType? document,
        string? identityNumber,
        string propertyName,
        CancellationToken cancellationToken)
    {
        if (document is not { } type || string.IsNullOrWhiteSpace(identityNumber))
        {
            return null;
        }

        var number = identityNumber.Trim();
        var packCode = await context.Schools
            .AsNoTracking()
            .Where(s => s.Id == schoolId)
            .Select(s => s.CountryPackCode)
            .SingleAsync(cancellationToken);

        if (!IdentityDocumentRules.ForCountryPack(packCode).Contains(type))
        {
            // A foreign field is refused as a forbidden write, not as a wrong value (EDP-5, REGION_FEATURE_NOT_ENABLED).
            throw new RegionFeatureNotEnabledException(type.ToString());
        }

        if (!IdentityDocumentRules.IsFormatConfirmed(type))
        {
            throw Refused(propertyName, ValidationMessages.IdentityFormatNotConfirmed);
        }

        if (!IdentityDocumentRules.IsValidNumber(type, number))
        {
            throw Refused(propertyName, ValidationMessages.IdentityNumberInvalid);
        }

        return (type, number);
    }

    private static EducationPortal.Application.Common.Exceptions.ValidationException Refused(string propertyName, string message) =>
        new([new ValidationFailure(propertyName, message)]);
}
