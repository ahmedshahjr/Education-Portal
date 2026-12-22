namespace EducationPortal.Application.Homework.Common;

/// <summary>A student's homework file as it is sent back for download (EDP-61). Served as an attachment only, never inline.</summary>
public sealed record HomeworkFileDto(string FileName, string ContentType, byte[] Content);
