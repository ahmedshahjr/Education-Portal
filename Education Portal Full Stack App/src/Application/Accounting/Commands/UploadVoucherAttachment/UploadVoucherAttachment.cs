using EducationPortal.Application.Accounting.Common;
using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Accounting.Commands.UploadVoucherAttachment;

/// <summary>Attaches a support document to a voucher (EDP-90). Needs the Accounting module and the Create right.</summary>
[Authorize(Module = ModuleCode.Accounting, Right = AccessRight.Create)]
public record UploadVoucherAttachmentCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    public Guid VoucherId { get; init; }

    public string? FileName { get; init; }

    public byte[] Content { get; init; } = [];
}

public class UploadVoucherAttachmentCommandValidator : AbstractValidator<UploadVoucherAttachmentCommand>
{
    public UploadVoucherAttachmentCommandValidator()
    {
        RuleFor(c => c.VoucherId).NotEmpty();
        RuleFor(c => c.FileName).MaximumLength(HomeworkFileRules.FileNameMaxLength);
        RuleFor(c => c.Content)
            .Must(content => content.Length <= HomeworkFileRules.MaxBytes)
            .WithMessage(_ => ValidationMessages.VoucherAttachmentTooLarge);
        RuleFor(c => c.Content)
            .Must(content => HomeworkFileRules.DetectContentType(content) is not null)
            .WithMessage(_ => ValidationMessages.VoucherAttachmentType);
    }
}

/// <summary>Scans the file and keeps it only when it is clean; a voucher keeps at most five (SEC-INPUT-04).</summary>
public class UploadVoucherAttachmentCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly ICurrentTenant _tenant;
    private readonly IHomeworkFileScanner _scanner;

    public UploadVoucherAttachmentCommandHandler(
        IApplicationDbContext context,
        ICampusAccess campusAccess,
        ICurrentTenant tenant,
        IHomeworkFileScanner scanner)
    {
        _context = context;
        _campusAccess = campusAccess;
        _tenant = tenant;
        _scanner = scanner;
    }

    public async Task Handle(UploadVoucherAttachmentCommand request, CancellationToken cancellationToken)
    {
        var voucher = await VoucherAttachmentScope.RequireVoucherAsync(
            _context, _campusAccess, _tenant, request.SchoolId, request.VoucherId, AccessRight.Create, cancellationToken);

        if (await _context.JournalEntryAttachments.CountAsync(a => a.JournalEntryId == voucher.Id, cancellationToken) >= JournalEntryAttachment.MaxPerVoucher)
        {
            throw CalendarRules.Invalid("Content", ValidationMessages.VoucherAttachmentLimit);
        }

        if (!await _scanner.IsCleanAsync(request.Content, cancellationToken))
        {
            throw CalendarRules.Invalid("Content", ValidationMessages.VoucherAttachmentInfected);
        }

        _context.JournalEntryAttachments.Add(
            JournalEntryAttachment.Create(voucher.SchoolId, voucher.CampusId, voucher.Id, request.FileName, request.Content));
        await _context.SaveChangesAsync(cancellationToken);
    }
}
