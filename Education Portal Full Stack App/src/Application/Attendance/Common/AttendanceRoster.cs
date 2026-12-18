using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Attendance.Common;

/// <summary>A student on the roll of a class: the key used by the database and the public id the API shows.</summary>
public sealed record RosterRow(int Id, Guid PublicId, string Name);

/// <summary>
/// The roll of a class offering (EDP-33): the students enrolled in it whose status is Active. A withdrawn or suspended student is
/// not on the roll, so a register cannot mark them.
/// </summary>
public static class AttendanceRoster
{
    public static IQueryable<RosterRow> ActiveStudents(IApplicationDbContext context, int classOfferingId) =>
        from enrolment in context.Enrolments.AsNoTracking()
        join profile in context.StudentProfiles.AsNoTracking() on enrolment.StudentUserDetailsId equals profile.UserDetailsId
        join person in context.UserDetails.AsNoTracking() on enrolment.StudentUserDetailsId equals person.Id
        where enrolment.ClassOfferingId == classOfferingId && profile.Status == StudentStatus.Active
        orderby person.FirstName, person.LastName, person.Id
        select new RosterRow(person.Id, person.PublicId, person.FirstName + " " + person.LastName);
}
