using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.StudentDirectory.Dtos;

/// <summary>One row of the student directory. Id is the student's person public id.</summary>
public sealed record StudentDirectoryItemDto(
    Guid Id,
    string FirstName,
    string? MiddleName,
    string LastName,
    string ClassApplied,
    DateOnly AdmissionDate,
    string GuardianPhone);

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
    StudentStatus Status);

/// <summary>One enrolment of a student: the class offering and its campus.</summary>
public sealed record StudentEnrolmentDto(
    Guid ClassOfferingId,
    Guid CampusId,
    ClassLevel Level,
    string AcademicYear);
