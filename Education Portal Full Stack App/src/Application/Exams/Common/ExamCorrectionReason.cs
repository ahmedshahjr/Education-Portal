using System.Text.Json;

namespace EducationPortal.Application.Exams.Common;

/// <summary>The reason a principal gives for reopening marks or taking results back (EDP-36, EDP-37), as the security audit log keeps it.</summary>
internal static class ExamCorrectionReason
{
    public const int MaxLength = Domain.Entities.MarkSheet.ReturnRemarksMaxLength;

    public static string AuditDetails(string reason) => JsonSerializer.Serialize(new Details(reason.Trim()));

    private sealed record Details(string Reason);
}
