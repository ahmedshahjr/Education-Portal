using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.StudentDirectory.Dtos;

/// <summary>
/// One row of the student directory. Id is the student's person public id. Roll number, campus and academic year come from the
/// student's latest enrolment on a campus the user may view (null when there is none).
/// </summary>
public sealed record StudentDirectoryItemDto(
    Guid Id,
    string FirstName,
    string? MiddleName,
    string LastName,
    string ClassApplied,
    DateOnly AdmissionDate,
    string GuardianPhone,
    string? AdmissionNumber,
    string? RollNumber,
    string? CampusName,
    string? AcademicYear,
    Gender Gender,
    StudentStatus Status);

/// <summary>A student's overview: the admission form and the classes the student is enrolled in, newest first.</summary>
public sealed record StudentProfileDto(
    Guid Id,
    string FirstName,
    string? MiddleName,
    string LastName,
    string? Phone,
    DateOnly DateOfBirth,
    Gender Gender,
    string FatherName,
    string Nationality,
    string Address,
    string City,
    string ClassApplied,
    string? PreviousSchool,
    string GuardianPhone,
    DateOnly AdmissionDate,
    IReadOnlyList<StudentEnrolmentDto> Enrolments,
    StudentStatus Status,
    string? HouseholdCode,
    IReadOnlyList<StudentGuardianDto> Guardians,
    IReadOnlyList<StudentStatusHistoryDto> StatusHistory);

/// <summary>A guardian linked to the student, with the four authority flags (EDP-31).</summary>
public sealed record StudentGuardianDto(
    Guid GuardianId,
    string Name,
    string? Phone,
    bool HasLegalCustody,
    bool CanCollectStudent,
    bool ReceivesAcademicNotices,
    bool ReceivesFinancialNotices);

/// <summary>One change of the student's status, with its reason and the day it took effect (EDP-30).</summary>
public sealed record StudentStatusHistoryDto(StudentStatus From, StudentStatus To, string Reason, DateOnly EffectiveDate);

/// <summary>One enrolment of a student: the class offering and its campus.</summary>
public sealed record StudentEnrolmentDto(
    Guid ClassOfferingId,
    Guid CampusId,
    ClassLevel Level,
    string AcademicYear);
