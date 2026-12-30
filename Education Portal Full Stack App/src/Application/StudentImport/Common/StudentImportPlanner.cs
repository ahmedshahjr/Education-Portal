using System.Globalization;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Identity;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.StudentAdmissions.Commands.CreateStudentAdmission;
using EducationPortal.Domain.Enums;
using FluentValidation.Results;
using ValidationException = EducationPortal.Application.Common.Exceptions.ValidationException;

namespace EducationPortal.Application.StudentImport.Common;

/// <summary>A row that passed every check: the admission to create and the class offering to enrol the student in.</summary>
public sealed record PlannedStudent(
    int RowNumber,
    CreateStudentAdmissionCommand Admission,
    int ClassOfferingId,
    (IdentityDocumentType Type, string Number)? Identity,
    string? AdmissionNumber,
    int? SectionId,
    decimal OpeningArrears);

/// <summary>The checked rows: the students that can be created, and every problem found. Nothing is saved by planning.</summary>
public sealed record StudentImportPlan(int TotalRows, IReadOnlyList<PlannedStudent> Students, IReadOnlyList<StudentImportRowError> Errors);

/// <summary>
/// Checks every row of an import file (EDP-32). A row is checked with the same validator as one admission made by hand
/// (<see cref="CreateStudentAdmissionCommandValidator"/>), with the same identity-number check, so the import never accepts
/// a student that the form would refuse. The class of each row must match exactly one class offering of the campus.
/// </summary>
public static class StudentImportPlanner
{
    private const string DateFormat = "yyyy-MM-dd";

    public static async Task<StudentImportPlan> PlanAsync(
        IApplicationDbContext context,
        int schoolId,
        int campusId,
        IReadOnlyList<StudentImportRow> rows,
        TimeProvider timeProvider,
        ImportOpeningArrears openingArrears,
        CancellationToken cancellationToken)
    {
        if (rows.Count == 0)
        {
            throw new ValidationException([new ValidationFailure(StudentImportColumns.Class, ValidationMessages.StudentImportNoRows)]);
        }

        if (rows.Count > StudentImportColumns.MaximumRows)
        {
            throw new ValidationException([new ValidationFailure(StudentImportColumns.Class, string.Format(CultureInfo.CurrentCulture, ValidationMessages.StudentImportTooManyRows, StudentImportColumns.MaximumRows))]);
        }

        var validator = new CreateStudentAdmissionCommandValidator(timeProvider);
        var classOfferings = await context.ClassOfferings.AsNoTracking()
            .Where(o => o.CampusId == campusId)
            .Select(o => new { o.Id, o.Level, o.SeatsAvailable })
            .ToListAsync(cancellationToken);

        var admissionNumbers = await ImportAdmissionNumberRules.LoadAsync(context, schoolId, campusId, rows, cancellationToken);

        var sections = await ImportSections.LoadAsync(context, campusId, cancellationToken);

        var errors = new List<StudentImportRowError>();
        var students = new List<PlannedStudent>();

        foreach (var row in rows)
        {
            var rowErrors = new List<StudentImportRowError>();
            var reported = new HashSet<string>(StringComparer.Ordinal);
            void Report(string column, string message)
            {
                rowErrors.Add(new StudentImportRowError(row.RowNumber, column, message));
                reported.Add(column);
            }

            // A required cell that is blank gets one plain message, not the validator's English default.
            foreach (var column in StudentImportColumns.Required)
            {
                if (row.Cell(column) is null)
                {
                    Report(column, ValidationMessages.StudentImportRequired);
                }
            }

            // A cell that a spreadsheet would read as a formula is refused, so an import never carries =HYPERLINK(...) or a
            // +/- formula into the records (EDP-32). Phone numbers may start with +, so the phone columns are checked for
            // the other signs only.
            foreach (var column in StudentImportColumns.All)
            {
                if (row.Cell(column) is { } cell && IsFormulaLike(column, cell))
                {
                    Report(column, ValidationMessages.StudentImportFormulaCell);
                }
            }

            var admissionNumber = row.Cell(StudentImportColumns.AdmissionNumber)?.ToUpperInvariant();
            if (admissionNumber is not null && !reported.Contains(StudentImportColumns.AdmissionNumber) && admissionNumbers.Check(admissionNumber) is { } refusal)
            {
                Report(StudentImportColumns.AdmissionNumber, refusal);
            }

            var dateOfBirth = ParseDate(row, StudentImportColumns.DateOfBirth, Report);
            var admissionDate = ParseDate(row, StudentImportColumns.AdmissionDate, Report);
            var gender = ParseEnum<Gender>(row, StudentImportColumns.Gender, Report);
            IdentityDocumentType? identityDocument = row.Cell(StudentImportColumns.IdentityDocument) is null
                ? null
                : ParseEnum<IdentityDocumentType>(row, StudentImportColumns.IdentityDocument, Report);

            var admission = new CreateStudentAdmissionCommand
            {
                FirstName = row.Cell(StudentImportColumns.FirstName) ?? string.Empty,
                MiddleName = row.Cell(StudentImportColumns.MiddleName),
                LastName = row.Cell(StudentImportColumns.LastName) ?? string.Empty,
                Phone = row.Cell(StudentImportColumns.Phone),
                DateOfBirth = dateOfBirth,
                Gender = gender,
                FatherName = row.Cell(StudentImportColumns.FatherName) ?? string.Empty,
                Nationality = row.Cell(StudentImportColumns.Nationality) ?? string.Empty,
                Address = row.Cell(StudentImportColumns.Address) ?? string.Empty,
                City = row.Cell(StudentImportColumns.City) ?? string.Empty,
                ClassApplied = row.Cell(StudentImportColumns.Class) ?? string.Empty,
                PreviousSchool = row.Cell(StudentImportColumns.PreviousSchool),
                GuardianPhone = row.Cell(StudentImportColumns.GuardianPhone) ?? string.Empty,
                AdmissionDate = admissionDate,
                IdentityDocument = identityDocument,
                IdentityNumber = row.Cell(StudentImportColumns.IdentityNumber),
            };

            foreach (var failure in validator.Validate(admission).Errors)
            {
                var column = ColumnFor(failure.PropertyName);
                if (!reported.Contains(column))
                {
                    Report(column, failure.ErrorMessage);
                }
            }

            (IdentityDocumentType Type, string Number)? identity = null;
            // Checked even when another cell of the row is wrong, so the preview shows every problem at once (EDP-32).
            if (!reported.Contains(StudentImportColumns.IdentityDocument) && !reported.Contains(StudentImportColumns.IdentityNumber))
            {
                try
                {
                    identity = await IdentityDocumentChecks.CheckAsync(
                        context, schoolId, admission.IdentityDocument, admission.IdentityNumber, nameof(CreateStudentAdmissionCommand.IdentityNumber), cancellationToken);
                }
                catch (ValidationException exception)
                {
                    foreach (var message in exception.Errors.Values.SelectMany(messages => messages))
                    {
                        Report(StudentImportColumns.IdentityNumber, message);
                    }
                }
            }

            var classOfferingId = 0;
            if (row.Cell(StudentImportColumns.Class) is { } classText && !reported.Contains(StudentImportColumns.Class))
            {
                if (!Enum.TryParse<ClassLevel>(classText.Replace(" ", string.Empty), ignoreCase: true, out var level) || !Enum.IsDefined(level))
                {
                    Report(StudentImportColumns.Class, ValidationMessages.StudentImportOptionInvalid);
                }
                else
                {
                    var matches = classOfferings.Where(o => o.Level == level).ToList();
                    if (matches.Count == 0)
                    {
                        Report(StudentImportColumns.Class, ValidationMessages.StudentImportClassNotOffered);
                    }
                    else if (matches.Count > 1)
                    {
                        Report(StudentImportColumns.Class, ValidationMessages.StudentImportClassAmbiguous);
                    }
                    else
                    {
                        classOfferingId = matches[0].Id;
                    }
                }
            }

            int? sectionId = null;
            if (row.Cell(StudentImportColumns.Section) is { } sectionName && classOfferingId != 0 && !reported.Contains(StudentImportColumns.Section))
            {
                sectionId = sections.Find(classOfferingId, sectionName);
                if (sectionId is null)
                {
                    Report(StudentImportColumns.Section, ValidationMessages.StudentImportSectionNotFound);
                }
            }

            var (arrears, arrearsRefusal) = openingArrears.Read(row.Cell(StudentImportColumns.OpeningArrears));
            if (arrearsRefusal is not null && !reported.Contains(StudentImportColumns.OpeningArrears))
            {
                Report(StudentImportColumns.OpeningArrears, arrearsRefusal);
            }

            if (rowErrors.Count > 0)
            {
                errors.AddRange(rowErrors);
            }
            else
            {
                students.Add(new PlannedStudent(row.RowNumber, admission, classOfferingId, identity, admissionNumber, sectionId, arrears));
            }
        }

        // A class takes no more children than it has free seats (EDP-32). The rows over the free seats are refused, so the
        // file is refused as a whole and nothing is saved, as the admission approval refuses a full class.
        var overflowRows = new HashSet<int>();
        foreach (var group in students.GroupBy(s => s.ClassOfferingId))
        {
            var free = classOfferings.First(o => o.Id == group.Key).SeatsAvailable;
            foreach (var overflow in group.Skip(Math.Max(0, free)))
            {
                errors.Add(new StudentImportRowError(overflow.RowNumber, StudentImportColumns.Class, ValidationMessages.SectionFull));
                overflowRows.Add(overflow.RowNumber);
            }
        }

        students.RemoveAll(s => overflowRows.Contains(s.RowNumber));

        return new StudentImportPlan(rows.Count, students, errors);
    }

    private static DateOnly ParseDate(StudentImportRow row, string column, Action<string, string> report)
    {
        var text = row.Cell(column);
        if (text is null)
        {
            return default;
        }

        if (DateOnly.TryParseExact(text, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            return date;
        }

        report(column, ValidationMessages.StudentImportDateInvalid);
        return default;
    }

    private static TEnum ParseEnum<TEnum>(StudentImportRow row, string column, Action<string, string> report)
        where TEnum : struct, Enum
    {
        var text = row.Cell(column);
        if (text is null)
        {
            return default;
        }

        if (Enum.TryParse<TEnum>(text.Replace(" ", string.Empty), ignoreCase: true, out var value) && Enum.IsDefined(value))
        {
            return value;
        }

        report(column, ValidationMessages.StudentImportOptionInvalid);
        return default;
    }

    private static string ColumnFor(string property) => property switch
    {
        nameof(CreateStudentAdmissionCommand.FirstName) => StudentImportColumns.FirstName,
        nameof(CreateStudentAdmissionCommand.MiddleName) => StudentImportColumns.MiddleName,
        nameof(CreateStudentAdmissionCommand.LastName) => StudentImportColumns.LastName,
        nameof(CreateStudentAdmissionCommand.Phone) => StudentImportColumns.Phone,
        nameof(CreateStudentAdmissionCommand.DateOfBirth) => StudentImportColumns.DateOfBirth,
        nameof(CreateStudentAdmissionCommand.Gender) => StudentImportColumns.Gender,
        nameof(CreateStudentAdmissionCommand.FatherName) => StudentImportColumns.FatherName,
        nameof(CreateStudentAdmissionCommand.Nationality) => StudentImportColumns.Nationality,
        nameof(CreateStudentAdmissionCommand.Address) => StudentImportColumns.Address,
        nameof(CreateStudentAdmissionCommand.City) => StudentImportColumns.City,
        nameof(CreateStudentAdmissionCommand.ClassApplied) => StudentImportColumns.Class,
        nameof(CreateStudentAdmissionCommand.PreviousSchool) => StudentImportColumns.PreviousSchool,
        nameof(CreateStudentAdmissionCommand.GuardianPhone) => StudentImportColumns.GuardianPhone,
        nameof(CreateStudentAdmissionCommand.AdmissionDate) => StudentImportColumns.AdmissionDate,
        nameof(CreateStudentAdmissionCommand.IdentityDocument) => StudentImportColumns.IdentityDocument,
        _ => StudentImportColumns.IdentityNumber,
    };

    private static bool IsFormulaLike(string column, string cell)
    {
        var first = cell[0];
        if (first is '=' or '@')
        {
            return true;
        }

        var isPhone = column is StudentImportColumns.Phone or StudentImportColumns.GuardianPhone;
        return !isPhone && first is '+' or '-';
    }
}
