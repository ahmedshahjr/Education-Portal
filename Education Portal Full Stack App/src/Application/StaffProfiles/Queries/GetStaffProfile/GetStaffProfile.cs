using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.StaffProfiles.Dtos;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.StaffProfiles.Queries.GetStaffProfile;

/// <summary>
/// One staff member's profile (EDP-52). Another school's profile is not found (SEC-AUTHZ-03), and a campus the user may not
/// see is refused. Needs the HR &amp; Payroll module with the View right.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.View)]
public record GetStaffProfileQuery
{
    public Guid Id { get; init; }
}

public class GetStaffProfileQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;

    public GetStaffProfileQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
    }

    public async Task<StaffProfileDto> Handle(GetStaffProfileQuery request, CancellationToken cancellationToken)
    {
        var staffId = await _context.StaffProfiles.ResolveIdAsync(request.Id, cancellationToken);
        var staff = await _context.StaffProfiles.AsNoTracking().FirstAsync(s => s.Id == staffId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(staff.CampusId, ModuleCode.HrPayroll, AccessRight.View, cancellationToken);

        var person = await _context.UserDetails.AsNoTracking().FirstAsync(u => u.Id == staff.UserDetailsId, cancellationToken);
        var campus = await _context.Campuses.AsNoTracking().FirstAsync(c => c.Id == staff.CampusId, cancellationToken);

        var homerooms = await (
            from assignment in _context.HomeroomAssignments.AsNoTracking()
            join offering in _context.ClassOfferings.AsNoTracking() on assignment.ClassOfferingId equals offering.Id
            where assignment.TeacherUserDetailsId == staff.UserDetailsId
            orderby offering.AcademicYear descending, offering.Level, assignment.Section
            select new HomeroomSectionDto { ClassLevel = offering.Level, Section = assignment.Section, AcademicYear = offering.AcademicYear })
            .ToListAsync(cancellationToken);

        var photoVersion = await _context.StaffPhotos.AsNoTracking()
            .Where(p => p.StaffProfileId == staff.Id)
            .Select(p => p.Version)
            .FirstOrDefaultAsync(cancellationToken);

        return new StaffProfileDto
        {
            PhotoVersion = photoVersion,
            BiometricPin = staff.BiometricPin,
            Certifications = staff.Certifications,
            HomeroomSections = homerooms,
            Id = staff.PublicId,
            PersonId = person.PublicId,
            EmployeeCode = staff.EmployeeCode,
            FirstName = person.FirstName,
            LastName = person.LastName,
            CampusId = campus.PublicId,
            CampusName = campus.Name,
            Track = staff.Track,
            ContractType = staff.ContractType,
            DateOfBirth = staff.DateOfBirth,
            JoiningDate = staff.JoiningDate,
            HighestQualification = staff.HighestQualification,
            MaxWeeklyPeriods = staff.MaxWeeklyPeriods,
            SubstituteEligible = staff.SubstituteEligible,
            EligibleGradeLevels = staff.EligibleGradeLevels.ToList(),
            SubjectSpecialisations = staff.SubjectSpecialisations.ToList(),
            Department = staff.Department,
            Designation = staff.Designation,
            ShiftRoster = staff.ShiftRoster,
            RegionalStaffIdLast4 = staff.RegionalStaffIdLast4,
            IbanLast4 = staff.IbanLast4,
            MonthlySalary = staff.MonthlySalary,
            MonthlyAllowance = staff.MonthlyAllowance,
        };
    }
}
