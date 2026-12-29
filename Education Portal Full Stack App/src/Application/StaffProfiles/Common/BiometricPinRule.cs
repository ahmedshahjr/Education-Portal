using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.StaffProfiles.Common;

/// <summary>One attendance device number belongs to one staff member of a school (EDP-52).</summary>
public static class BiometricPinRule
{
    public static async Task EnsureBiometricPinFreeAsync(this IApplicationDbContext context, string? pin, int? ownProfileId, CancellationToken cancellationToken)
    {
        var value = pin?.Trim();
        if (string.IsNullOrEmpty(value))
        {
            return;
        }

        if (await context.StaffProfiles.AnyAsync(s => s.BiometricPin == value && s.Id != ownProfileId, cancellationToken))
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException(
                [new ValidationFailure("BiometricPin", ValidationMessages.StaffBiometricPinInUse)]);
        }
    }
}
