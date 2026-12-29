/**
 * The column names of the import workbook, as the server reads them (StudentImportColumns on the server). The names are
 * what staff see in the first row and in the error report, so they match exactly, ignoring case.
 */
export const IMPORT_COLUMNS = {
  admissionNumber: 'Admission #',
  firstName: 'First name',
  middleName: 'Middle name',
  lastName: 'Last name',
  phone: 'Phone',
  dateOfBirth: 'Date of birth',
  gender: 'Gender',
  fatherName: 'Father name',
  nationality: 'Nationality',
  address: 'Address',
  city: 'City',
  class: 'Class',
  section: 'Section',
  previousSchool: 'Previous school',
  guardianPhone: 'Guardian phone',
  admissionDate: 'Admission date',
  identityDocument: 'Identity document',
  identityNumber: 'Identity number',
  openingArrears: 'Opening arrears',
} as const;

export type ImportColumn = (typeof IMPORT_COLUMNS)[keyof typeof IMPORT_COLUMNS];

/** Every column, in template order. */
export const ALL_IMPORT_COLUMNS: readonly ImportColumn[] = Object.values(IMPORT_COLUMNS);

/** The columns the file must have (StudentImportColumns.Required on the server). */
export const REQUIRED_IMPORT_COLUMNS: readonly ImportColumn[] = [
  IMPORT_COLUMNS.firstName,
  IMPORT_COLUMNS.lastName,
  IMPORT_COLUMNS.dateOfBirth,
  IMPORT_COLUMNS.gender,
  IMPORT_COLUMNS.fatherName,
  IMPORT_COLUMNS.nationality,
  IMPORT_COLUMNS.address,
  IMPORT_COLUMNS.city,
  IMPORT_COLUMNS.class,
  IMPORT_COLUMNS.guardianPhone,
  IMPORT_COLUMNS.admissionDate,
];

/** The most student rows one file may hold (StudentImportColumns.MaximumRows on the server). */
export const IMPORT_MAX_ROWS = 1000;
