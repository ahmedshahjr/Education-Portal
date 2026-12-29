using System.Globalization;
using System.Text.Json;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.HrPayroll.Queries.GetStaffClearanceHistory;

/// <summary>The status and expiry date of a clearance after the recorded changes so far.</summary>
internal sealed record ClearanceState(ClearanceStatus Status, DateOnly? ExpiryDate)
{
    /// <summary>Applies one change audit entry's list of <c>{"property", "old", "new"}</c> values.</summary>
    public ClearanceState Apply(string changes)
    {
        var next = this;
        using var document = JsonDocument.Parse(changes);
        foreach (var change in document.RootElement.EnumerateArray())
        {
            var property = change.GetProperty("property").GetString();
            var value = change.GetProperty("new").GetString();
            if (property == nameof(StaffClearance.Status) && Enum.TryParse<ClearanceStatus>(value, out var status))
            {
                next = next with { Status = status };
            }
            else if (property == nameof(StaffClearance.ExpiryDate))
            {
                next = next with { ExpiryDate = DateOnly.TryParse(value, CultureInfo.InvariantCulture, out var date) ? date : null };
            }
        }

        return next;
    }
}
