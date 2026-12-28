using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Hostel.Common;

/// <summary>A bed a student holds, or held, in a hostel room. Open while <see cref="EndedOn"/> is null.</summary>
public sealed record HostelBedAllocationDto(Guid Id, Guid RoomId, Guid StudentId, DateOnly StartedOn, DateOnly? EndedOn, HostelBedEndReason? EndReason);
