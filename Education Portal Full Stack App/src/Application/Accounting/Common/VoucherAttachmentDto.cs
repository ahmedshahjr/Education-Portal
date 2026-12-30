namespace EducationPortal.Application.Accounting.Common;

/// <summary>One support document of a voucher, without its bytes (EDP-90). Id is the attachment's public id.</summary>
public sealed record VoucherAttachmentDto(Guid Id, string FileName, string ContentType, int SizeBytes);

/// <summary>A support document with its bytes, for download. Served as an attachment only, never inline.</summary>
public sealed record VoucherAttachmentFileDto(string FileName, string ContentType, byte[] Content);
