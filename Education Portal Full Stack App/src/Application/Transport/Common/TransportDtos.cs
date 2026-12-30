using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Transport.Common;

/// <summary>A school vehicle of a campus. Ids are public ids (ENG-ID-02).</summary>
public sealed record VehicleDto(Guid Id, Guid CampusId, string PlateNumber, int SeatCapacity, DateOnly FitnessExpiry, DateOnly InsuranceExpiry, DriverCompliance DriverStatus, DriverCompliance ConductorStatus, int SeatsTaken, Guid? DriverId, string? DriverName, Guid? ConductorId, string? ConductorName, string? RouteNames);

/// <summary>A transport route of a campus. Ids are public ids (ENG-ID-02).</summary>
public sealed record TransportRouteDto(Guid Id, Guid CampusId, string Name, int StopCount, bool PendingApproval);

/// <summary>A stop of a route, in pickup order. Ids are public ids (ENG-ID-02).</summary>
public sealed record RouteStopDto(Guid Id, string Name, TimeOnly PickupTime, int Sequence, decimal MonthlyFee, TimeOnly? DropOffTime);

/// <summary>A route with its stops in order. Ids are public ids (ENG-ID-02).</summary>
public sealed record TransportRouteDetailDto(Guid Id, Guid CampusId, string Name, IReadOnlyList<RouteStopDto> Stops, Guid? VehicleId, RouteApprovalDto Approval);

/// <summary>
/// Whether a route's changes wait for approval (EDP-90). <see cref="ChangeNumber"/> is sent back with the approval;
/// <see cref="ChangedByMe"/> lets the screen hide the button from whoever made a waiting change.
/// </summary>
public sealed record RouteApprovalDto(DateTimeOffset? PendingSince, DateTimeOffset? ApprovedAt, int ChangeNumber, bool ChangedByMe);

/// <summary>A student's open seat on a route: who, at which stop, since when. Ids are public ids (ENG-ID-02).</summary>
/// <summary>A student seat of a campus's routes, with its route, vehicle, stop and monthly fee, for the allocation list (EDP-71).</summary>
public sealed record TransportAllocationDto(Guid Id, Guid StudentId, string StudentName, Guid RouteId, string RouteName, Guid? VehicleId, Guid StopId, string StopName, decimal MonthlyFee, DateOnly StartedOn, DateOnly? EndedOn, bool IsActive, string? CurrencyCode, int CurrencyDecimals, ClassLevel? Level, string? SectionName);

public sealed record RouteAllocationDto(Guid Id, Guid StudentId, string StudentName, Guid StopId, string StopName, DateOnly StartedOn);
