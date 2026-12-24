using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Hostel.Common;

/// <summary>A hostel building of a campus. Ids are public ids (ENG-ID-02).</summary>
public sealed record HostelBuildingDto(Guid Id, Guid CampusId, string Name, SchoolGenderPolicy GenderPolicy);

/// <summary>A room of a hostel building. Ids are public ids (ENG-ID-02).</summary>
public sealed record HostelRoomDto(Guid Id, Guid BuildingId, string RoomNumber, int BedCapacity, decimal? MonthlyRate);
