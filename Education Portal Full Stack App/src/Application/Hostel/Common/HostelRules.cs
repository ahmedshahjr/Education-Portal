using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Domain.Entities;
using FluentValidation.Results;

namespace EducationPortal.Application.Hostel.Common;

/// <summary>Rules shared by the hostel commands (Hostel module, EDP-72 slice 1).</summary>
public static class HostelRules
{
    public static void BuildingFields<T>(AbstractValidator<T> validator, Func<T, string> name, Func<T, decimal?> monthlyMessRate)
    {
        validator.RuleFor(b => name(b)).NotEmpty().MaximumLength(HostelBuilding.NameMaxLength).OverridePropertyName("Name");
        validator.RuleFor(b => monthlyMessRate(b)).GreaterThanOrEqualTo(0m).When(b => monthlyMessRate(b) is not null).OverridePropertyName("MonthlyMessRate");
    }

    public static void RoomFields<T>(AbstractValidator<T> validator, Func<T, string> roomNumber, Func<T, int> bedCapacity, Func<T, decimal?> monthlyRate)
    {
        validator.RuleFor(r => roomNumber(r)).NotEmpty().MaximumLength(HostelRoom.RoomNumberMaxLength).OverridePropertyName("RoomNumber");
        validator.RuleFor(r => bedCapacity(r)).GreaterThan(0).OverridePropertyName("BedCapacity");
        validator.RuleFor(r => monthlyRate(r)).GreaterThanOrEqualTo(0m).When(r => monthlyRate(r) is not null).OverridePropertyName("MonthlyRate");
    }

    public static EducationPortal.Application.Common.Exceptions.ValidationException Invalid(string property, string message) =>
        new([new ValidationFailure(property, message)]);

    /// <summary>Throws a validation error when the campus already has a building with the name.</summary>
    public static async Task EnsureBuildingNameFreeAsync(IApplicationDbContext context, int campusId, string name, CancellationToken cancellationToken)
    {
        var trimmed = name.Trim();
        if (await context.HostelBuildings.AnyAsync(b => b.CampusId == campusId && b.Name == trimmed, cancellationToken))
        {
            throw Invalid("Name", ValidationMessages.HostelBuildingNameTaken);
        }
    }

    /// <summary>Throws a validation error when the building already has a room with the number (numbers are stored upper-case).</summary>
    public static async Task EnsureRoomNumberFreeAsync(IApplicationDbContext context, int buildingId, string roomNumber, CancellationToken cancellationToken)
    {
        var normalized = roomNumber.Trim().ToUpperInvariant();
        if (await context.HostelRooms.AnyAsync(r => r.BuildingId == buildingId && r.RoomNumber == normalized, cancellationToken))
        {
            throw Invalid("RoomNumber", ValidationMessages.HostelRoomNumberTaken);
        }
    }
}
