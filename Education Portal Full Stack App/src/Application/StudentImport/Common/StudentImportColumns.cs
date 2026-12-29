namespace EducationPortal.Application.StudentImport.Common;

/// <summary>
/// The column names of the import workbook, in the order of the template. The names are what staff see in the first row and
/// in the error report, so changing one is a visible change to the template.
/// </summary>
public static class StudentImportColumns
{
    /// <summary>The largest file the import reads, in bytes.</summary>
    public const int MaximumFileBytes = 5 * 1024 * 1024;

    /// <summary>The most student rows one file may hold, so one commit stays a bounded transaction.</summary>
    public const int MaximumRows = 1000;

    /// <summary>Optional: the admission number the student keeps. Blank means the system issues the next one.</summary>
    public const string AdmissionNumber = "Admission #";
    public const string FirstName = "First name";
    public const string MiddleName = "Middle name";
    public const string LastName = "Last name";
    public const string Phone = "Phone";
    public const string DateOfBirth = "Date of birth";
    public const string Gender = "Gender";
    public const string FatherName = "Father name";
    public const string Nationality = "Nationality";
    public const string Address = "Address";
    public const string City = "City";
    public const string Class = "Class";
    /// <summary>Optional: the name of a section of the row's class. Blank leaves the student without a section.</summary>
    public const string Section = "Section";
    public const string PreviousSchool = "Previous school";
    public const string GuardianPhone = "Guardian phone";
    public const string AdmissionDate = "Admission date";
    public const string IdentityDocument = "Identity document";
    public const string IdentityNumber = "Identity number";
    /// <summary>Optional: what the student already owes in fees (EDP-42). Needs the Fees module and the right to create fees.</summary>
    public const string OpeningArrears = "Opening arrears";

    /// <summary>The most one student's opening arrears may be.</summary>
    public const decimal MaximumOpeningArrears = 1_000_000_000m;

    /// <summary>Every column, in template order.</summary>
    public static readonly IReadOnlyList<string> All =
    [
        AdmissionNumber, FirstName, MiddleName, LastName, Phone, DateOfBirth, Gender, FatherName, Nationality, Address, City, Class, Section,
        PreviousSchool, GuardianPhone, AdmissionDate, IdentityDocument, IdentityNumber, OpeningArrears,
    ];

    /// <summary>The columns the file must have. Optional cells may be blank; these headers must exist.</summary>
    public static readonly IReadOnlyList<string> Required =
    [
        FirstName, LastName, DateOfBirth, Gender, FatherName, Nationality, Address, City, Class, GuardianPhone, AdmissionDate,
    ];
}
