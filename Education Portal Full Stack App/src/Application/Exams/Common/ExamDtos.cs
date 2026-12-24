using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Exams.Common;

/// <summary>An exam term in a list: its name, academic year and campus, and how many of its mark sheets are approved.</summary>
public sealed record ExamTermDto(Guid Id, string Name, string AcademicYear, Guid CampusId, int PaperCount, int ApprovedCount);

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

/// <summary>One student's row on a mark sheet: the obtained marks, or null while none is entered.</summary>
public sealed record MarkSheetRowDto(Guid StudentId, string StudentName, decimal? ObtainedMarks, bool Passed);

/// <summary>
/// A mark sheet with its roster, for the teacher's entry grid and the principal's review. The average and pass percentage cover
/// the students who have marks. Editable is true while the teacher may change the marks.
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
    decimal? ClassAverage,
    decimal? PassPercentage,
    IReadOnlyList<MarkSheetRowDto> Rows);
