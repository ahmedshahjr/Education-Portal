import { AbstractControl } from '@angular/forms';
import { ClassLevel, Gender, IdentityDocumentType } from '../../web-api-client';
import { isValidPhone, PHONE_MAX_LENGTH } from '../../shared/validation/contact-validators';
import { identityNumberValidator } from '../../shared/validation/identity-number-validators';
import { IMPORT_COLUMNS, ImportColumn, IMPORT_MAX_ROWS } from './student-import.columns';
import { ImportFileError, ImportRow } from './student-import.rows';
import { ImportPreview, ImportRowError } from './student-import.logic';

/*
 * The client's twin of the server's row rules (StudentImportPlanner and CreateStudentAdmissionCommandValidator). A wrong
 * row is shown before the file is sent. The server still checks every row and decides the save, so a difference here is a
 * convenience problem, not a hole. Keep the limits and the order of the checks in step with the server.
 */

/** Limits of the student record (StudentProfile and UserDetails constants on the server). */
export const NAME_MAX_LENGTH = 100;
export const FATHER_NAME_MAX_LENGTH = 100;
export const NATIONALITY_MAX_LENGTH = 60;
export const ADDRESS_MAX_LENGTH = 300;
export const CITY_MAX_LENGTH = 100;
export const CLASS_MAX_LENGTH = 50;
export const PREVIOUS_SCHOOL_MAX_LENGTH = 200;
export const MINIMUM_AGE_YEARS = 3;
export const MAXIMUM_AGE_YEARS = 30;
export const MAXIMUM_ADMISSION_DAYS_AHEAD = 366;

/** The most one student's opening arrears may be (StudentImportColumns.MaximumOpeningArrears on the server). */
export const MAXIMUM_OPENING_ARREARS = 1_000_000_000;

/** The longest identity number any document is accepted with (IdentityDocumentRules.NumberMaxLength on the server). */
const IDENTITY_MAX_LENGTH = 32;

/** What the checks need from the school and the campus. */
export interface ImportRules {
  /** Today's UTC date as yyyy-MM-dd. */
  today: string;
  /** The identity documents the school's country asks for. */
  documents: readonly IdentityDocumentType[];
  /** The campus the file is imported to (its public id). */
  campusId: string;
  /** The four-digit code of that campus, which every admission number of it carries. */
  campusCode: string;
  /** The class offerings of the school, with their campus public id and level. */
  offerings: readonly { campusId: string | undefined; level: ClassLevel | undefined }[];
}

interface Ymd {
  y: number;
  m: number;
  d: number;
}

/** Checks every row and returns the preview the page shows. A file over the row limit is refused as a whole. */
export function checkImportRows(rows: readonly ImportRow[], rules: ImportRules): ImportPreview {
  if (rows.length > IMPORT_MAX_ROWS) {
    throw new ImportFileError('tooManyRows');
  }

  const errors: ImportRowError[] = [...rows.flatMap((row) => checkImportRow(row, rules)), ...repeatedAdmissionNumbers(rows)];
  const rowsWithErrors = new Set(errors.map((e) => e.rowNumber)).size;
  return { totalRows: rows.length, validRows: rows.length - rowsWithErrors, errors };
}

/** Each later row that gives an admission number already used higher up in the file. */
function repeatedAdmissionNumbers(rows: readonly ImportRow[]): ImportRowError[] {
  const seen = new Set<string>();
  return rows.flatMap((row) => {
    const number = row.cells[IMPORT_COLUMNS.admissionNumber]?.toUpperCase();
    if (!number || !seen.has(number)) {
      seen.add(number ?? '');
      return [];
    }
    return [{ rowNumber: row.rowNumber, column: IMPORT_COLUMNS.admissionNumber, message: admissionNumberRepeatedMessage() }];
  });
}

/** Every problem of one row, at most one per column, in the order the server checks them. */
export function checkImportRow(row: ImportRow, rules: ImportRules): ImportRowError[] {
  const errors: ImportRowError[] = [];
  const reported = new Set<ImportColumn>();
  const report = (column: ImportColumn, message: string) => {
    if (!reported.has(column)) {
      reported.add(column);
      errors.push({ rowNumber: row.rowNumber, column, message });
    }
  };
  const cell = (column: ImportColumn) => row.cells[column];

  const admissionNumber = cell(IMPORT_COLUMNS.admissionNumber)?.toUpperCase();
  if (admissionNumber && !(/^ADM-\d{4}-\d{4}-\d{4}$/.test(admissionNumber) && admissionNumber.startsWith(`ADM-${rules.campusCode}-`))) {
    report(IMPORT_COLUMNS.admissionNumber, admissionNumberMessage());
  }

  // Parsing first: a value that cannot be read is reported and not checked any further.
  const dateOfBirth = parseDateCell(cell(IMPORT_COLUMNS.dateOfBirth), IMPORT_COLUMNS.dateOfBirth, report);
  const admissionDate = parseDateCell(cell(IMPORT_COLUMNS.admissionDate), IMPORT_COLUMNS.admissionDate, report);
  parseOption(cell(IMPORT_COLUMNS.gender), Object.values(Gender), IMPORT_COLUMNS.gender, report);
  const document = parseOption(cell(IMPORT_COLUMNS.identityDocument), Object.values(IdentityDocumentType), IMPORT_COLUMNS.identityDocument, report);

  // Required text and the length limits.
  requiredText(cell(IMPORT_COLUMNS.firstName), IMPORT_COLUMNS.firstName, NAME_MAX_LENGTH, report);
  maxText(cell(IMPORT_COLUMNS.middleName), IMPORT_COLUMNS.middleName, NAME_MAX_LENGTH, report);
  requiredText(cell(IMPORT_COLUMNS.lastName), IMPORT_COLUMNS.lastName, NAME_MAX_LENGTH, report);
  maxText(cell(IMPORT_COLUMNS.phone), IMPORT_COLUMNS.phone, PHONE_MAX_LENGTH, report);
  if (cell(IMPORT_COLUMNS.phone) && !isValidPhone(cell(IMPORT_COLUMNS.phone) ?? '')) {
    report(IMPORT_COLUMNS.phone, phoneMessage());
  }
  if (!cell(IMPORT_COLUMNS.gender)) {
    report(IMPORT_COLUMNS.gender, requiredMessage());
  }
  requiredText(cell(IMPORT_COLUMNS.fatherName), IMPORT_COLUMNS.fatherName, FATHER_NAME_MAX_LENGTH, report);
  requiredText(cell(IMPORT_COLUMNS.nationality), IMPORT_COLUMNS.nationality, NATIONALITY_MAX_LENGTH, report);
  requiredText(cell(IMPORT_COLUMNS.address), IMPORT_COLUMNS.address, ADDRESS_MAX_LENGTH, report);
  requiredText(cell(IMPORT_COLUMNS.city), IMPORT_COLUMNS.city, CITY_MAX_LENGTH, report);
  requiredText(cell(IMPORT_COLUMNS.class), IMPORT_COLUMNS.class, CLASS_MAX_LENGTH, report);
  maxText(cell(IMPORT_COLUMNS.previousSchool), IMPORT_COLUMNS.previousSchool, PREVIOUS_SCHOOL_MAX_LENGTH, report);
  requiredText(cell(IMPORT_COLUMNS.guardianPhone), IMPORT_COLUMNS.guardianPhone, PHONE_MAX_LENGTH, report);
  if (cell(IMPORT_COLUMNS.guardianPhone) && !isValidPhone(cell(IMPORT_COLUMNS.guardianPhone) ?? '')) {
    report(IMPORT_COLUMNS.guardianPhone, phoneMessage());
  }

  // Dates: the birth date is not in the future, the admission date is not before it and not too far ahead, and the
  // age on the admission date is within the limits (checked only when both dates are in order).
  if (!cell(IMPORT_COLUMNS.dateOfBirth)) {
    report(IMPORT_COLUMNS.dateOfBirth, requiredMessage());
  }
  if (!cell(IMPORT_COLUMNS.admissionDate)) {
    report(IMPORT_COLUMNS.admissionDate, requiredMessage());
  }
  if (dateOfBirth && compareYmd(dateOfBirth, parseYmd(rules.today)!) > 0) {
    report(IMPORT_COLUMNS.dateOfBirth, birthInFutureMessage());
  }
  if (admissionDate && dateOfBirth) {
    if (compareYmd(admissionDate, dateOfBirth) < 0) {
      report(IMPORT_COLUMNS.admissionDate, admissionBeforeBirthMessage());
    } else if (compareYmd(admissionDate, addDays(parseYmd(rules.today)!, MAXIMUM_ADMISSION_DAYS_AHEAD)) > 0) {
      report(IMPORT_COLUMNS.admissionDate, admissionTooFarMessage());
    } else {
      const age = ageYears(dateOfBirth, admissionDate);
      if (age < MINIMUM_AGE_YEARS || age > MAXIMUM_AGE_YEARS) {
        report(IMPORT_COLUMNS.dateOfBirth, ageMessage());
      }
    }
  }

  // The identity document and its number go together, and the number has the document's format.
  const number = cell(IMPORT_COLUMNS.identityNumber);
  maxText(number, IMPORT_COLUMNS.identityNumber, IDENTITY_MAX_LENGTH, report);
  if (!reported.has(IMPORT_COLUMNS.identityDocument) && (document === undefined) !== (number === undefined)) {
    report(IMPORT_COLUMNS.identityNumber, identityPairMessage());
  }

  // The identity check and the class check run only when the rest of the row is in order, as on the server.
  if (errors.length === 0 && document && number) {
    if (!rules.documents.includes(document)) {
      report(IMPORT_COLUMNS.identityDocument, documentNotInCountryMessage());
    } else {
      const check = identityNumberValidator(document)({ value: number } as AbstractControl);
      if (check) {
        report(IMPORT_COLUMNS.identityNumber, identityCheckMessage(check));
      }
    }
  }

  const classText = cell(IMPORT_COLUMNS.class);
  if (classText && !reported.has(IMPORT_COLUMNS.class)) {
    const level = parseLevel(classText);
    if (!level) {
      report(IMPORT_COLUMNS.class, optionMessage());
    } else {
      const matches = rules.offerings.filter((o) => o.campusId === rules.campusId && o.level === level).length;
      if (matches === 0) {
        report(IMPORT_COLUMNS.class, classNotOfferedMessage());
      } else if (matches > 1) {
        report(IMPORT_COLUMNS.class, classAmbiguousMessage());
      }
    }
  }

  // Opening arrears are optional: a plain number with at most two decimals. Whether the school may bring them in is
  // decided by the server (the Fees module and the right to create fees).
  const arrears = cell(IMPORT_COLUMNS.openingArrears);
  if (arrears && !(/^\d+(\.\d{1,2}0*)?$|^\d*\.\d{1,2}0*$/.test(arrears) && Number(arrears) <= MAXIMUM_OPENING_ARREARS)) {
    report(IMPORT_COLUMNS.openingArrears, arrearsMessage());
  }

  return errors;
}

function requiredText(value: string | undefined, column: ImportColumn, max: number, report: (c: ImportColumn, m: string) => void): void {
  if (!value) {
    report(column, requiredMessage());
    return;
  }
  maxText(value, column, max, report);
}

function maxText(value: string | undefined, column: ImportColumn, max: number, report: (c: ImportColumn, m: string) => void): void {
  if (value && value.length > max) {
    report(column, tooLongMessage(max));
  }
}

/** A date cell: yyyy-MM-dd only. Blank gives nothing (the required check reports it). */
function parseDateCell(value: string | undefined, column: ImportColumn, report: (c: ImportColumn, m: string) => void): Ymd | undefined {
  if (!value) {
    return undefined;
  }
  const parsed = parseYmd(value);
  if (!parsed) {
    report(column, dateInvalidMessage());
    return undefined;
  }
  return parsed;
}

/** A closed list read by name, ignoring case and spaces, as the server does. */
function parseOption<T extends string>(value: string | undefined, options: readonly T[], column: ImportColumn, report: (c: ImportColumn, m: string) => void): T | undefined {
  if (!value) {
    return undefined;
  }
  const key = value.replace(/ /g, '').toLowerCase();
  const found = options.find((o) => o.toLowerCase() === key);
  if (!found) {
    report(column, optionMessage());
  }
  return found;
}

function parseLevel(value: string): ClassLevel | undefined {
  const key = value.replace(/ /g, '').toLowerCase();
  return Object.values(ClassLevel).find((level) => level.toLowerCase() === key);
}

/** The message of a failed identity check from shared/validation (the same format rules as the server). */
function identityCheckMessage(error: Record<string, boolean>): string {
  if (error['notConfirmed']) {
    return identityNotConfirmedMessage();
  }
  if (error['maxlength']) {
    return tooLongMessage(IDENTITY_MAX_LENGTH);
  }
  return identityNumberMessage();
}

/** Parses yyyy-MM-dd strictly; null when the text is not a real calendar date. */
export function parseYmd(text: string): Ymd | null {
  const match = /^(\d{4})-(\d{2})-(\d{2})$/.exec(text);
  if (!match) {
    return null;
  }
  const y = Number(match[1]);
  const m = Number(match[2]);
  const d = Number(match[3]);
  const date = new Date(Date.UTC(y, m - 1, d));
  return date.getUTCFullYear() === y && date.getUTCMonth() === m - 1 && date.getUTCDate() === d ? { y, m, d } : null;
}

function compareYmd(a: Ymd, b: Ymd): number {
  return a.y - b.y || a.m - b.m || a.d - b.d;
}

function addDays(value: Ymd, days: number): Ymd {
  const date = new Date(Date.UTC(value.y, value.m - 1, value.d + days));
  return { y: date.getUTCFullYear(), m: date.getUTCMonth() + 1, d: date.getUTCDate() };
}

/** The age in whole years on a day (StudentProfile.AgeOn): a 29 February birthday counts as 28 February in other years. */
export function ageYears(dateOfBirth: Ymd, on: Ymd): number {
  let age = on.y - dateOfBirth.y;
  const leap = (on.y % 4 === 0 && on.y % 100 !== 0) || on.y % 400 === 0;
  const birthdayDay = dateOfBirth.m === 2 && dateOfBirth.d === 29 && !leap ? 28 : dateOfBirth.d;
  const birthdayThisYear: Ymd = { y: on.y, m: dateOfBirth.m, d: birthdayDay };
  if (compareYmd(on, birthdayThisYear) < 0) {
    age--;
  }
  return age;
}

/* The messages. Each is a translatable text (ENG-I18N); the ids are kept under import.err.* in every locale. */

const admissionNumberMessage = () => $localize`:@@import.err.admissionNumber:Use the format ADM-CCCC-YYYY-NNNN with the code of this campus.`;
const admissionNumberRepeatedMessage = () => $localize`:@@import.err.admissionNumberRepeated:This admission number is in the file more than once.`;
const requiredMessage = () => $localize`:@@import.err.required:This value is required.`;
const tooLongMessage = (max: number) => $localize`:@@import.err.tooLong:This value is longer than ${max}:max: characters.`;
const phoneMessage = () => $localize`:@@import.err.phone:Enter a valid phone number.`;
const dateInvalidMessage = () => $localize`:@@import.err.date:Use the date format yyyy-MM-dd.`;
const optionMessage = () => $localize`:@@import.err.option:Choose one of the listed values.`;
const birthInFutureMessage = () => $localize`:@@import.err.birthInFuture:The birth date cannot be in the future.`;
const admissionBeforeBirthMessage = () => $localize`:@@import.err.admissionBeforeBirth:The admission date cannot be before the birth date.`;
const admissionTooFarMessage = () => $localize`:@@import.err.admissionTooFar:The admission date is too far ahead.`;
const ageMessage = () => $localize`:@@import.err.age:The student must be ${MINIMUM_AGE_YEARS}:min: to ${MAXIMUM_AGE_YEARS}:max: years old on the admission date.`;
const identityPairMessage = () => $localize`:@@import.err.identityPair:Give the identity document and its number together.`;
const documentNotInCountryMessage = () => $localize`:@@import.err.documentNotInCountry:This document is not used in the school's country.`;
const identityNotConfirmedMessage = () => $localize`:@@import.err.identityNotConfirmed:The format of this document is not confirmed yet.`;
const arrearsMessage = () => $localize`:@@import.err.openingArrears:Enter the amount as a number, for example 1500 or 1500.50.`;
const identityNumberMessage = () => $localize`:@@import.err.identityNumber:The number is not in the format of this document.`;
const classNotOfferedMessage = () => $localize`:@@import.err.classNotOffered:This class is not offered on the campus.`;
const classAmbiguousMessage = () => $localize`:@@import.err.classAmbiguous:More than one class offering matches this class.`;

/** The file-level messages, shown above the table. */
export function fileErrorMessage(error: ImportFileError): string {
  switch (error.reason) {
    case 'unreadable':
      return $localize`:@@import.err.fileUnreadable:The file could not be read as an Excel workbook.`;
    case 'noRows':
      return $localize`:@@import.err.noRows:The file has no student rows.`;
    case 'columnMissing':
      return $localize`:@@import.err.columnMissing:The column ${error.column}:column: is missing from the first row.`;
    case 'tooManyRows':
      return $localize`:@@import.err.tooManyRows:The file has more than ${IMPORT_MAX_ROWS}:max: rows. Split it into smaller files.`;
  }
}
