using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Exams.Common;

/// <summary>An exam term in a list: its name, academic year, campus and grading scale, how many of its mark sheets are approved, and whether it is published.</summary>
public sealed record ExamTermDto(
    Guid Id, string Name, string AcademicYear, Guid CampusId, string CampusName, string GradingScaleName, int PaperCount, int ApprovedCount, bool IsPublished);

/// <summary>One subject paper in a list, with the state of its mark sheet.</summary>
public sealed record MarkSheetSummaryDto(
    Guid PaperId,
    Guid AssessmentId,
    Guid ExamTermId,
    string CourseName,
    DateOnly PaperDate,
    decimal MaximumMarks,
    decimal PassingMarks,
    MarkSheetStatus Status,
    string? ReturnRemarks);

/// <summary>
/// One mark sheet in the list across terms: its term, campus, class with the sections the class has, subject, teacher, who sent it
/// for review and when, and its state. SubmittedByName is null when it was not sent yet or an account without a person sent it.
/// </summary>
public sealed record MarkSheetListItemDto(
    Guid PaperId,
    Guid ExamTermId,
    string TermName,
    string AcademicYear,
    Guid CampusId,
    string CampusName,
    ClassLevel ClassLevel,
    IReadOnlyList<string> SectionNames,
    string CourseName,
    string TeacherName,
    string? SubmittedByName,
    DateTimeOffset? SubmittedAt,
    MarkSheetStatus Status);

/// <summary>One step of a mark sheet's history. ByName is null when an account without a person did it, such as an administrator's.</summary>
public sealed record MarkSheetEventDto(MarkSheetAction Action, string? ByName, DateTimeOffset At, string? Remarks);

/// <summary>
/// One student's row on a mark sheet: the obtained marks (null while none is entered, and for an exempt student), whether it passed,
/// the roll and admission numbers, the grade the term's scale gives the marks (null when there is none), and the absent and exempt flags.
/// </summary>
public sealed record MarkSheetRowDto(
    Guid StudentId,
    string StudentName,
    decimal? ObtainedMarks,
    bool Passed,
    string? RollNumber,
    string? AdmissionNumber,
    string? Grade,
    bool IsAbsent,
    bool IsExempt,
    string? Remarks);

/// <summary>
/// A mark sheet with its roster, for the teacher's entry grid and the principal's review. The average and pass percentage cover
/// the students who have marks. Editable is true while the teacher may change the marks. TermPublished is true while the term's results are published, when an approved sheet cannot be reopened.
/// </summary>
public sealed record MarkSheetDetailDto(
    Guid PaperId,
    Guid AssessmentId,
    string CourseName,
    DateOnly PaperDate,
    decimal MaximumMarks,
    decimal PassingMarks,
    MarkSheetStatus Status,
    string? ReturnRemarks,
    bool Editable,
    bool TermPublished,
    decimal? ClassAverage,
    decimal? PassPercentage,
    IReadOnlyList<MarkSheetRowDto> Rows);
