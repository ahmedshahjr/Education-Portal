using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Attendance.Common;

/// <summary>A student on the roll of a class: the key used by the database and the public id the API shows.</summary>
public sealed record RosterRow(int Id, Guid PublicId, string Name);

/// <summary>
/// The roll of a section (EDP-33): the students on its section roster whose status is Active. A withdrawn or suspended student is
/// not on the roll, so a register cannot mark them.
/// </summary>
public static class AttendanceRoster
{
    public static IQueryable<RosterRow> ActiveStudents(IApplicationDbContext context, int sectionId) =>
        from member in context.SectionStudents.AsNoTracking()
        join profile in context.StudentProfiles.AsNoTracking() on member.StudentUserDetailsId equals profile.UserDetailsId
        join person in context.UserDetails.AsNoTracking() on member.StudentUserDetailsId equals person.Id
        where member.SectionId == sectionId && profile.Status == StudentStatus.Active
        orderby person.FirstName, person.LastName, person.Id
        select new RosterRow(person.Id, person.PublicId, person.FirstName + " " + person.LastName);
}
