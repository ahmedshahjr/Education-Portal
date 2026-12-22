namespace EducationPortal.Application.Transport.Common;

/// <summary>A school vehicle of a campus. Ids are public ids (ENG-ID-02).</summary>
public sealed record VehicleDto(Guid Id, Guid CampusId, string PlateNumber, int SeatCapacity, DateOnly FitnessExpiry, DateOnly InsuranceExpiry);

/// <summary>A transport route of a campus. Ids are public ids (ENG-ID-02).</summary>
public sealed record TransportRouteDto(Guid Id, Guid CampusId, string Name);
