using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.StudentStatusChanges.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.StudentStatusChanges.Queries.GetTransferCertificateDocument;

/// <summary>One issued Transfer Certificate, with what it prints (EDP-30). The number is checked against the student.</summary>
[Authorize(Module = ModuleCode.Students, Right = AccessRight.View)]
public record GetTransferCertificateDocumentQuery(Guid StudentId, string Number);

/// <summary>The content of a Transfer Certificate. The student's name and dates are personal data: nothing here is logged.</summary>
public sealed record TransferCertificateDocumentDto(
    string SchoolName,
    string StudentName,
    DateOnly AdmissionDate,
    DateOnly? LeftOn,
    StudentStatus Status,
    string Number,
    DateOnly IssuedOn);

public class GetTransferCertificateDocumentQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly ICampusAccess _campusAccess;

    public GetTransferCertificateDocumentQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _context = context;
        _tenant = tenant;
        _campusAccess = campusAccess;
    }

    public async Task<TransferCertificateDocumentDto> Handle(GetTransferCertificateDocumentQuery request, CancellationToken cancellationToken)
    {
        var schoolId = _tenant.SchoolId;
        var profile = await StudentLeavingAccess.FindStudentAsync(_context, schoolId, request.StudentId, cancellationToken);
        await StudentLeavingAccess.EnsureEnrolledCampusesAsync(_context, _campusAccess, schoolId, profile, request.StudentId, AccessRight.View, cancellationToken);

        var certificate = await _context.TransferCertificates
            .FirstOrDefaultAsync(t => t.StudentUserDetailsId == profile.UserDetailsId && t.Number == request.Number, cancellationToken)
            ?? throw new NotFoundException(request.Number, nameof(TransferCertificate));

        var names = await _context.UserDetails
            .Where(u => u.Id == profile.UserDetailsId)
            .Select(u => new { u.FirstName, u.MiddleName, u.LastName })
            .FirstAsync(cancellationToken);
        var schoolName = await _context.Schools.Where(s => s.Id == schoolId).Select(s => s.Name).FirstAsync(cancellationToken);
        var leftOn = await _context.StudentStatusChanges
            .Where(c => c.StudentUserDetailsId == profile.UserDetailsId && (c.To == StudentStatus.Withdrawn || c.To == StudentStatus.TransferredOut))
            .OrderByDescending(c => c.EffectiveDate)
            .Select(c => (DateOnly?)c.EffectiveDate)
            .FirstOrDefaultAsync(cancellationToken);

        var studentName = string.Join(' ', new[] { names.FirstName, names.MiddleName, names.LastName }.Where(n => !string.IsNullOrWhiteSpace(n)));
        return new TransferCertificateDocumentDto(schoolName, studentName, profile.AdmissionDate, leftOn, profile.Status, certificate.Number, certificate.IssuedOn);
    }
}
