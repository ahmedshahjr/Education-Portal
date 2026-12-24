using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Hostel.Common;

/// <summary>A hostel building of a campus. Ids are public ids (ENG-ID-02).</summary>
public sealed record HostelBuildingDto(Guid Id, Guid CampusId, string Name, SchoolGenderPolicy GenderPolicy, decimal? MonthlyMessRate);

/// <summary>A room of a hostel building. Ids are public ids (ENG-ID-02).</summary>
public sealed record HostelRoomDto(Guid Id, Guid BuildingId, string RoomNumber, int BedCapacity, decimal? MonthlyRate);

/** A member of staff named as warden of a hostel building. The id is the staff member's person public id. */
public sealed record HostelWardenDto(Guid StaffId, string Name);
