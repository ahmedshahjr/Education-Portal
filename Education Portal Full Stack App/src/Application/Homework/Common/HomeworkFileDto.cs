namespace EducationPortal.Application.Homework.Common;

/// <summary>A student's homework file as it is sent back for download (EDP-61). Served as an attachment only, never inline.</summary>
public sealed record HomeworkFileDto(string FileName, string ContentType, byte[] Content);

/// <summary>One file of a homework submission, without its bytes, for the list of files (EDP-61). Id is the file's public id.</summary>
public sealed record HomeworkFileInfoDto(Guid Id, string FileName, string ContentType, int SizeBytes);
