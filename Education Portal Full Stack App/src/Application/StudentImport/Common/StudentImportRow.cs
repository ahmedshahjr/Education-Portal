namespace EducationPortal.Application.StudentImport.Common;

/// <summary>One data row of the import workbook: its sheet row number (the header is row 1) and its cells by column name.</summary>
public sealed record StudentImportRow(int RowNumber, IReadOnlyDictionary<string, string?> Cells)
{
    /// <summary>The trimmed cell, or <c>null</c> when it is blank or the column is absent.</summary>
    public string? Cell(string column)
    {
        var value = Cells.GetValueOrDefault(column)?.Trim();
        return string.IsNullOrEmpty(value) ? null : value;
    }
}
