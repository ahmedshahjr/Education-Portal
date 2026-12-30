using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A school vehicle of a campus (EDP-71, table <c>transport.Vehicles</c>). Plates are unique per campus. Its fitness and insurance
/// expiry dates are kept so the fleet list can flag them; the driver gate is a later step.
/// </summary>
public class Vehicle : BaseAuditableEntity, ITenantOwned
{
    public const int PlateNumberMaxLength = 20;
    public const int MaxSeatCapacity = 200;

    private Vehicle()
    {
        // For EF Core.
    }

    private Vehicle(int schoolId, int campusId, string plateNumber, int seatCapacity, DateOnly fitnessExpiry, DateOnly insuranceExpiry)
    {
        SchoolId = schoolId;
        CampusId = campusId;
        PlateNumber = plateNumber;
        SeatCapacity = seatCapacity;
        FitnessExpiry = fitnessExpiry;
        InsuranceExpiry = insuranceExpiry;
    }

    public static Vehicle Create(int schoolId, int campusId, string plateNumber, int seatCapacity, DateOnly fitnessExpiry, DateOnly insuranceExpiry)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        EnsureSeatCapacity(seatCapacity);

        return new Vehicle(schoolId, campusId, NormalizePlate(plateNumber), seatCapacity, fitnessExpiry, insuranceExpiry);
    }

    /// <summary>Corrects the vehicle's details. It stays on its campus, because its routes belong to that campus.</summary>
    public void Update(string plateNumber, int seatCapacity, DateOnly fitnessExpiry, DateOnly insuranceExpiry)
    {
        EnsureSeatCapacity(seatCapacity);

        PlateNumber = NormalizePlate(plateNumber);
        SeatCapacity = seatCapacity;
        FitnessExpiry = fitnessExpiry;
        InsuranceExpiry = insuranceExpiry;
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public string PlateNumber { get; private set; } = string.Empty;

    public int SeatCapacity { get; private set; }

    public DateOnly FitnessExpiry { get; private set; }

    public DateOnly InsuranceExpiry { get; private set; }

    /// <summary>The staff member who drives the vehicle. Their driving licence and police clearance are checked when assigned and when students are seated.</summary>
    public int? DriverUserDetailsId { get; private set; }

    public void AssignDriver(int userDetailsId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(userDetailsId);
        DriverUserDetailsId = userDetailsId;
    }

    /// <summary>Removes the driver, for example when the staff member leaves the school. The vehicle keeps its students' stops.</summary>
    public void ClearDriver() => DriverUserDetailsId = null;

    /// <summary>The conductor who rides with the vehicle and keeps the boarding log (EDP-71). Their clearances are checked when assigned.</summary>
    public int? ConductorUserDetailsId { get; private set; }

    public void AssignConductor(int userDetailsId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(userDetailsId);
        ConductorUserDetailsId = userDetailsId;
    }

    public void ClearConductor() => ConductorUserDetailsId = null;

    private static string NormalizePlate(string plateNumber)
    {
        if (string.IsNullOrWhiteSpace(plateNumber))
        {
            throw new ArgumentException("A vehicle needs a plate number.", nameof(plateNumber));
        }

        var plate = plateNumber.Trim().ToUpperInvariant();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(plate.Length, PlateNumberMaxLength, nameof(plateNumber));
        return plate;
    }

    private static void EnsureSeatCapacity(int seatCapacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(seatCapacity);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(seatCapacity, MaxSeatCapacity);
    }
}
