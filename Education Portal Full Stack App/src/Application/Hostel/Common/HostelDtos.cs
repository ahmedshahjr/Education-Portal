using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Hostel.Common;

/// <summary>A hostel building of a campus. Ids are public ids (ENG-ID-02).</summary>
public sealed record HostelBuildingDto(Guid Id, Guid CampusId, string Name, SchoolGenderPolicy GenderPolicy, decimal? MonthlyMessRate, string? CurrencyCode, int CurrencyDecimals);

/// <summary>A room of a hostel building. Ids are public ids (ENG-ID-02).</summary>
public sealed record HostelRoomDto(Guid Id, Guid BuildingId, string RoomNumber, int BedCapacity, decimal? MonthlyRate, string? CurrencyCode, int CurrencyDecimals);

/** A member of staff named as warden of a hostel building. The id is the staff member's person public id. */
public sealed record HostelWardenDto(Guid StaffId, string Name);

/// <summary>A boarder of a room in today's roll call. Present is null until the roll call is recorded (EDP-72).</summary>
public sealed record HostelRollCallRowDto(Guid AllocationId, Guid StudentId, string StudentName, bool? Present);
