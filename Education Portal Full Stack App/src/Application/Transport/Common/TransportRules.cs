using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Domain.Entities;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Transport.Common;

/// <summary>Rules shared by the transport commands (EDP-71).</summary>
public static class TransportRules
{
    public static void VehicleFields<T>(AbstractValidator<T> validator, Func<T, string> plate, Func<T, int> seats)
    {
        validator.RuleFor(v => plate(v)).NotEmpty().MaximumLength(Vehicle.PlateNumberMaxLength).OverridePropertyName("PlateNumber");
        validator.RuleFor(v => seats(v)).InclusiveBetween(1, Vehicle.MaxSeatCapacity).OverridePropertyName("SeatCapacity");
    }

    public static void RouteName<T>(AbstractValidator<T> validator, Func<T, string> name)
    {
        validator.RuleFor(r => name(r)).NotEmpty().MaximumLength(TransportRoute.NameMaxLength).OverridePropertyName("Name");
    }

    public static EducationPortal.Application.Common.Exceptions.ValidationException Invalid(string property, string message) =>
        new([new ValidationFailure(property, message)]);

    /// <summary>Refuses a plate another vehicle of the campus has. <paramref name="exceptVehicleId"/> is the vehicle being edited.</summary>
    public static async Task EnsurePlateFreeAsync(IApplicationDbContext context, int campusId, string plate, CancellationToken cancellationToken, int? exceptVehicleId = null)
    {
        var normalized = plate.Trim().ToUpperInvariant();
        if (await context.Vehicles.AnyAsync(v => v.CampusId == campusId && v.PlateNumber == normalized && v.Id != exceptVehicleId, cancellationToken))
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure("PlateNumber", ValidationMessages.TransportPlateTaken)]);
        }
    }

    public static async Task EnsureRouteNameFreeAsync(IApplicationDbContext context, int campusId, string name, CancellationToken cancellationToken)
    {
        var trimmed = name.Trim();
        if (await context.TransportRoutes.AnyAsync(r => r.CampusId == campusId && r.Name == trimmed, cancellationToken))
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure("Name", ValidationMessages.TransportRouteNameTaken)]);
        }
    }

    /// <summary>The signed-in account, which a route change is recorded against (EDP-90).</summary>
    public static string RequireUser(IUser user) => user.Id ?? throw new ForbiddenAccessException();

    /// <summary>Saves a change to a route. A change that collides with another change or an approval is refused, not lost.</summary>
    public static async Task SaveRouteChangeAsync(IApplicationDbContext context, CancellationToken cancellationToken)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw Invalid("RouteId", ValidationMessages.TransportRouteChanged);
        }
    }
}
