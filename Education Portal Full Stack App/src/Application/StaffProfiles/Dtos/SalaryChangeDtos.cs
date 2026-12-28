using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.StaffProfiles.Dtos;

/// <summary>One salary change request of a staff member (EDP-52), newest first.</summary>
public record SalaryChangeDto
{
    public Guid Id { get; init; }

    public decimal Amount { get; init; }

    public SalaryChangeStatus Status { get; init; }

    public DateTimeOffset RequestedAt { get; init; }

    public DateTimeOffset? DecidedAt { get; init; }
}
