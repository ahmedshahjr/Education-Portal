using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Homework.Common;

/// <summary>A published assignment as the API returns it. Ids are public (Guid), never the internal int (ADR-008).</summary>
public sealed record AssignmentDto(
    Guid Id,
    Guid CourseId,
    Guid CampusId,
    string Title,
    string? Instructions,
    DateTimeOffset PublishedAt,
    DateTimeOffset DueAt,
    AssignmentSubmissionMode SubmissionMode,
    decimal? MaxMarks);
