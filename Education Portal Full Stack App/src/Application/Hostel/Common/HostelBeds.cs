using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Hostel.Common;

/// <summary>
/// Bed rules shared by the hostel commands (EDP-72): eligibility, the gender policy of a building, and the free-bed lock.
/// </summary>
public static class HostelBeds
{
    /// <summary>
    /// Locks the room row for the rest of the transaction, then refuses when every bed of the room is taken. The lock makes two
    /// allocations for the last bed queue: under READ COMMITTED the count runs after the lock, so it sees the bed taken first.
    /// Must be called inside <see cref="IApplicationDbContext.ExecuteInTransactionAsync{T}"/>.
    /// </summary>
    public static async Task EnsureFreeBedAsync(IApplicationDbContext context, HostelRoom room, CancellationToken cancellationToken)
    {
        await context.HostelRooms
            .Where(r => r.Id == room.Id)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.BedCapacity, r => r.BedCapacity), cancellationToken);

        var occupied = await context.HostelBedAllocations.CountAsync(a => a.RoomId == room.Id && a.EndedOn == null, cancellationToken);
        if (occupied >= room.BedCapacity)
        {
            throw HostelRules.Invalid("RoomId", ValidationMessages.HostelRoomFull);
        }
    }

    /// <summary>A student can be given a bed when they are active and enrolled at the campus of the room.</summary>
    public static async Task EnsureEligibleAsync(IApplicationDbContext context, StudentProfile profile, int campusId, CancellationToken cancellationToken)
    {
        if (profile.Status != StudentStatus.Active)
        {
            throw HostelRules.Invalid("StudentId", ValidationMessages.HostelStudentNotActive);
        }

        var enrolledHere = await (
            from enrolment in context.Enrolments
            join offering in context.ClassOfferings on enrolment.ClassOfferingId equals offering.Id
            where enrolment.SchoolId == profile.SchoolId && enrolment.StudentUserDetailsId == profile.UserDetailsId && offering.CampusId == campusId
            select enrolment.Id).AnyAsync(cancellationToken);
        if (!enrolledHere)
        {
            throw HostelRules.Invalid("StudentId", ValidationMessages.HostelStudentNotOnCampus);
        }
    }

    /// <summary>
    /// A boys-only or girls-only building takes only students of that gender. A co-educational building takes any student.
    /// Other genders are refused by the single-gender buildings (the policy is the rule, the gender is data about the child).
    /// </summary>
    public static void EnsureGenderAllowed(StudentProfile profile, SchoolGenderPolicy policy)
    {
        var allowed = policy switch
        {
            SchoolGenderPolicy.BoysOnly => profile.Gender == Gender.Male,
            SchoolGenderPolicy.GirlsOnly => profile.Gender == Gender.Female,
            _ => true,
        };
        if (!allowed)
        {
            throw HostelRules.Invalid("StudentId", ValidationMessages.HostelGenderNotAllowed);
        }
    }

    /// <summary>
    /// Closes the open bed of a student who leaves the school (withdrawal or transfer out). The bed closes on the day the change
    /// takes effect, or on the day it was given when that is later. Does nothing when the student holds no bed.
    /// </summary>
    public static async Task ReleaseStudentBedAsync(IApplicationDbContext context, int studentUserDetailsId, DateOnly endedOn, CancellationToken cancellationToken)
    {
        var open = await context.HostelBedAllocations
            .Where(a => a.StudentUserDetailsId == studentUserDetailsId && a.EndedOn == null)
            .ToListAsync(cancellationToken);
        foreach (var allocation in open)
        {
            allocation.End(endedOn < allocation.StartedOn ? allocation.StartedOn : endedOn, HostelBedEndReason.CheckedOut);
        }
    }
}
