using System.Globalization;
using ValidationException = EducationPortal.Application.Common.Exceptions.ValidationException;
using EducationPortal.Application.Common.Localization;
using FluentValidation.Results;

namespace EducationPortal.Application.StudentImport.Common;

/// <summary>
/// The file-level refusals of the student import, for the readers of the file in Infrastructure. The texts are the
/// localized <c>ValidationMessages</c>, kept here so the Infrastructure layer needs no access to them.
/// </summary>
public static class StudentImportFailures
{
    public static ValidationException FileInvalid() =>
        new([new ValidationFailure(StudentImportColumns.Class, ValidationMessages.StudentImportFileInvalid)]);

    public static ValidationException NoRows() =>
        new([new ValidationFailure(StudentImportColumns.Class, ValidationMessages.StudentImportNoRows)]);

    public static ValidationException ColumnMissing(string column) =>
        new([new ValidationFailure(column, string.Format(CultureInfo.CurrentCulture, ValidationMessages.StudentImportColumnMissing, column))]);
}
