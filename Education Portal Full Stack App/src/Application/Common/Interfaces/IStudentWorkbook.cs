using EducationPortal.Application.StudentImport.Common;

namespace EducationPortal.Application.Common.Interfaces;

/// <summary>
/// Reads the Excel workbook used for bulk student import (EDP-32) and writes its blank template. The implementation
/// lives in Infrastructure; the rules that check the rows live in the Application layer, so they never depend on the file
/// format.
/// </summary>
public interface IStudentWorkbook
{
    /// <summary>
    /// Returns one entry per data row, from the second row down. Cells are keyed by the names in
    /// <see cref="StudentImportColumns"/>; a blank cell is <c>null</c>; a date cell is already text as yyyy-MM-dd.
    /// Throws <c>ValidationException</c> when the bytes are not a readable workbook or a required column is missing.
    /// </summary>
    IReadOnlyList<StudentImportRow> ReadRows(byte[] content);

    /// <summary>A workbook with the column names in the first row and one example row.</summary>
    byte[] CreateTemplate();

    /// <summary>
    /// A workbook listing each error of a refused import: the row, the column and the message. Only the fixed texts are
    /// written, never a cell's content, so the report holds no student data.
    /// </summary>
    byte[] CreateErrorReport(IReadOnlyList<StudentImportRowError> errors);
}
