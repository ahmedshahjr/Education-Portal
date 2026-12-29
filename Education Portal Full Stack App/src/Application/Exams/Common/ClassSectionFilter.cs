using EducationPortal.Application.Exams.Queries.GetExamResults;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Exams.Common;

/// <summary>
/// The class and section a batch download is narrowed to (EDP-37), as a result row shows them. Without a class level every student
/// is kept. With one, a student is kept when both the level and the section name match; no section name means the students of that
/// class who are in no section.
/// </summary>
public sealed record ClassSectionFilter(ClassLevel? ClassLevel, string? SectionName)
{
    public IReadOnlyList<ExamResultRowDto> Apply(IReadOnlyList<ExamResultRowDto> rows) =>
        ClassLevel is null
            ? rows
            : rows.Where(r => r.ClassLevel == ClassLevel && r.SectionName == (string.IsNullOrEmpty(SectionName) ? null : SectionName)).ToList();
}
