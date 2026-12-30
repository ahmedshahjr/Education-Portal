import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';
import {
  ClearanceStanding,
  ClearanceStatus,
  ClearanceType,
  Department,
  NonTeachingDepartment,
  IbanChangeStatus, SalaryChangeStatus,
  StaffComplianceStatus,
  StaffEmploymentStatus,
  ShiftRoster,
  ShiftRoster2,
  StaffContractType,
  StaffTrack,
  TeachingSubject,
} from '../../web-api-client';
import { ageOn } from '../../shared/validation/date-validators';

/** The limits the server checks (StaffProfile), repeated here so the form says what is wrong before it is sent. */
/** The label of a clearance type, in the user's language. Same message ids as the staff clearances screen. */
export function clearanceTypeLabel(type: ClearanceType): string {
  switch (type) {
    case ClearanceType.DrivingLicence:
      return $localize`:@@staffClearances.type.drivingLicence:Driving licence`;
    case ClearanceType.PoliceClearance:
      return $localize`:@@staffClearances.type.policeClearance:Police clearance`;
    case ClearanceType.GoodConductCertificate:
      return $localize`:@@staffClearances.type.goodConduct:Good conduct certificate`;
    case ClearanceType.TeachingPermit:
      return $localize`:@@staffClearances.type.teachingPermit:Teaching permit`;
    case ClearanceType.MedicalFitness:
      return $localize`:@@staffClearances.type.medicalFitness:Medical fitness certificate`;
    case ClearanceType.WorkPermit:
      return $localize`:@@staffClearances.type.workPermit:Work permit`;
  }
}

/** The label of the status a user sets on a clearance, in the user's language. */
export function clearanceStatusLabel(status: ClearanceStatus): string {
  switch (status) {
    case ClearanceStatus.Pending:
      return $localize`:@@staffClearances.status.pending:Pending`;
    case ClearanceStatus.Verified:
      return $localize`:@@staffClearances.status.verified:Verified`;
    case ClearanceStatus.Failed:
      return $localize`:@@staffClearances.status.failed:Failed`;
  }
}

/** The label of a clearance's standing today, in the user's language. Same message ids as the staff clearances screen. */
export function clearanceStandingLabel(standing: ClearanceStanding): string {
  switch (standing) {
    case ClearanceStanding.Pending:
      return $localize`:@@staffClearances.standing.pending:Pending`;
    case ClearanceStanding.Verified:
      return $localize`:@@staffClearances.standing.verified:Verified`;
    case ClearanceStanding.ExpiringSoon:
      return $localize`:@@staffClearances.standing.expiringSoon:Expiring soon`;
    case ClearanceStanding.Expired:
      return $localize`:@@staffClearances.standing.expired:Expired`;
    case ClearanceStanding.Failed:
      return $localize`:@@staffClearances.standing.failed:Failed`;
  }
}

export const STAFF_MIN_AGE = 18;
export const STAFF_MIN_WEEKLY_PERIODS = 1;
export const STAFF_MAX_WEEKLY_PERIODS = 45;
export const STAFF_QUALIFICATION_MAX_LENGTH = 100;
export const STAFF_DESIGNATION_MAX_LENGTH = 100;
export const STAFF_IBAN_MIN_LENGTH = 15;
export const STAFF_IBAN_MAX_LENGTH = 34;
export const STAFF_REGIONAL_ID_MAX_LENGTH = 30;

/** A staff member must be at least 18 on the given day (the server's StaffTooYoung). Blank dates are left to `required`. */
export function adultOnValidator(today: Date): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const dob = control.value as Date | null;
    return dob && ageOn(dob, today) < STAFF_MIN_AGE ? { tooYoung: true } : null;
  };
}

/**
 * A field that is required only on one track (the server's StaffTrack rules). The validator reads the track from the form
 * group, so the page re-checks these fields when the track changes.
 */
export function requiredOnTrack(track: StaffTrack): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const current = control.parent?.get('track')?.value as StaffTrack | null | undefined;
    if (current !== track) {
      return null;
    }
    const value = control.value as unknown;
    return value === null || value === undefined || value === '' ? { required: true } : null;
  };
}

/** The weekly period cap on the teaching track: a whole number from 1 to 45. */
export function weeklyPeriodsValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const track = control.parent?.get('track')?.value as StaffTrack | null | undefined;
    if (track !== StaffTrack.Teaching) {
      return null;
    }
    const value = control.value as number | null;
    if (value === null || value === undefined || value === ('' as unknown as number)) {
      return { required: true };
    }
    return Number.isInteger(value) && value >= STAFF_MIN_WEEKLY_PERIODS && value <= STAFF_MAX_WEEKLY_PERIODS
      ? null
      : { periodsOutOfRange: true };
  };
}

/**
 * The department is sent as the generated client's `Department` type. NSwag emits a nullable enum reference as a class, so the
 * value is cast here: the request body is still the enum's name, which is what the server reads.
 */
export function departmentForApi(value: NonTeachingDepartment | null | undefined): Department | undefined {
  return value ? (value as unknown as Department) : undefined;
}

/** The largest monthly salary the server accepts (StaffSalaryChange.MaxAmount). */
export const STAFF_SALARY_MAX = 10_000_000;

export function salaryStatusLabel(status: SalaryChangeStatus | undefined): string {
  switch (status) {
    case SalaryChangeStatus.Approved:
      return $localize`:@@staff.salaryApproved:Approved`;
    case SalaryChangeStatus.Rejected:
      return $localize`:@@staff.salaryRejected:Rejected`;
    default:
      return $localize`:@@staff.salaryPending:Pending`;
  }
}

export function ibanStatusLabel(status: IbanChangeStatus | undefined): string {
  switch (status) {
    case IbanChangeStatus.Approved:
      return $localize`:@@staff.ibanApproved:Approved`;
    case IbanChangeStatus.Rejected:
      return $localize`:@@staff.ibanRejected:Rejected`;
    default:
      return $localize`:@@staff.ibanPending:Waiting for approval`;
  }
}

export const STAFF_BIOMETRIC_PIN_MAX_LENGTH = 20;
export const STAFF_CERTIFICATIONS_MAX_LENGTH = 500;
/** Digits only, the server's rule for the attendance device number. */
export const STAFF_BIOMETRIC_PIN_PATTERN = /^\s*(\d+\s*)?$/;

/** The photo's address; the version makes the browser fetch a replaced photo. */
export function staffPhotoUrl(baseUrl: string, id: string | undefined, version: string | null | undefined): string | null {
  return id && version ? `${baseUrl}/api/StaffProfiles/${id}/photo?v=${encodeURIComponent(version)}` : null;
}

export function trackLabel(track: StaffTrack): string {
  return track === StaffTrack.Teaching
    ? $localize`:@@staff.trackTeaching:Teaching`
    : $localize`:@@staff.trackNonTeaching:Non-teaching`;
}

export function contractLabel(contract: StaffContractType): string {
  switch (contract) {
    case StaffContractType.Permanent:
      return $localize`:@@staff.contractPermanent:Permanent`;
    case StaffContractType.Contractual:
      return $localize`:@@staff.contractContractual:Contractual`;
    case StaffContractType.Visiting:
      return $localize`:@@staff.contractVisiting:Visiting`;
    case StaffContractType.Probationary:
      return $localize`:@@staff.contractProbationary:Probationary`;
  }
}

export function departmentLabel(department: NonTeachingDepartment): string {
  switch (department) {
    case NonTeachingDepartment.Admin:
      return $localize`:@@staff.deptAdmin:Admin`;
    case NonTeachingDepartment.Accounts:
      return $localize`:@@staff.deptAccounts:Accounts`;
    case NonTeachingDepartment.FrontDesk:
      return $localize`:@@staff.deptFrontDesk:Front desk`;
    case NonTeachingDepartment.Library:
      return $localize`:@@staff.deptLibrary:Library`;
    case NonTeachingDepartment.Lab:
      return $localize`:@@staff.deptLab:Lab`;
    case NonTeachingDepartment.It:
      return $localize`:@@staff.deptIt:IT`;
    case NonTeachingDepartment.Transport:
      return $localize`:@@staff.deptTransport:Transport`;
    case NonTeachingDepartment.Hostel:
      return $localize`:@@staff.deptHostel:Hostel`;
    case NonTeachingDepartment.Security:
      return $localize`:@@staff.deptSecurity:Security`;
    case NonTeachingDepartment.Maintenance:
      return $localize`:@@staff.deptMaintenance:Maintenance`;
  }
}

export function shiftLabel(shift: ShiftRoster): string {
  switch (shift) {
    case ShiftRoster.Morning:
      return $localize`:@@staff.shiftMorning:Morning`;
    case ShiftRoster.Afternoon:
      return $localize`:@@staff.shiftAfternoon:Afternoon`;
    case ShiftRoster.Night:
      return $localize`:@@staff.shiftNight:Night`;
    case ShiftRoster.Rotating:
      return $localize`:@@staff.shiftRotating:Rotating`;
  }
}

/** The shift is sent as the generated client's `ShiftRoster2` type; see `departmentForApi` for why. */
export function shiftForApi(value: ShiftRoster | null | undefined): ShiftRoster2 | undefined {
  return value ? (value as unknown as ShiftRoster2) : undefined;
}

/**
 * Mirrors the server's IBAN rule (ISO 13616, mod-97): spaces are ignored, letters are upper-cased, the length is 15 to 34,
 * two letters and two digits come first, and the rearranged number leaves remainder 1.
 */
export function isValidIban(value: string): boolean {
  const iban = value.replace(/\s+/g, '').toUpperCase();
  if (iban.length < STAFF_IBAN_MIN_LENGTH || iban.length > STAFF_IBAN_MAX_LENGTH) {
    return false;
  }

  if (!/^[A-Z]{2}[0-9]{2}[A-Z0-9]+$/.test(iban)) {
    return false;
  }

  let remainder = 0;
  for (const ch of iban.slice(4) + iban.slice(0, 4)) {
    const digits = /[0-9]/.test(ch) ? ch : String(ch.charCodeAt(0) - 55);
    for (const digit of digits) {
      remainder = (remainder * 10 + Number(digit)) % 97;
    }
  }

  return remainder === 1;
}

/** An empty IBAN leaves the saved one unchanged; a filled one must be valid. */
export function ibanValidator(): ValidatorFn {
  return (control) => {
    const value = typeof control.value === 'string' ? control.value.trim() : '';
    return value === '' || isValidIban(value) ? null : { iban: true };
  };
}

/** An empty regional staff id leaves the saved one unchanged; a filled one uses letters, digits and dashes, up to 30. */
export function regionalStaffIdValidator(): ValidatorFn {
  return (control) => {
    const value = typeof control.value === 'string' ? control.value.trim() : '';
    if (value === '') {
      return null;
    }

    return value.length <= STAFF_REGIONAL_ID_MAX_LENGTH && /^[A-Za-z0-9-]+$/.test(value) ? null : { regionalStaffId: true };
  };
}

/**
 * Mirrors the server's allowance rule (EDP-59): zero or more, at most the salary limit, with at most two decimals.
 * The server checks it again.
 */
export function allowanceValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const value = control.value;
    if (value === null || value === undefined || value === '') {
      return null;
    }

    const amount = Number(value);
    if (!Number.isFinite(amount) || amount < 0) {
      return { allowanceMin: true };
    }

    if (amount > STAFF_SALARY_MAX) {
      return { allowanceMax: true };
    }

    return Math.round(amount * 100) === amount * 100 ? null : { allowancePrecision: true };
  };
}


/** The name of a subject in the fixed catalogue (EDP-52). */
export function subjectLabel(subject: TeachingSubject): string {
  switch (subject) {
    case TeachingSubject.Mathematics:
      return $localize`:@@staff.subjectMathematics:Mathematics`;
    case TeachingSubject.English:
      return $localize`:@@staff.subjectEnglish:English`;
    case TeachingSubject.Urdu:
      return $localize`:@@staff.subjectUrdu:Urdu`;
    case TeachingSubject.Arabic:
      return $localize`:@@staff.subjectArabic:Arabic`;
    case TeachingSubject.IslamicStudies:
      return $localize`:@@staff.subjectIslamicStudies:Islamic studies`;
    case TeachingSubject.Science:
      return $localize`:@@staff.subjectScience:Science`;
    case TeachingSubject.Physics:
      return $localize`:@@staff.subjectPhysics:Physics`;
    case TeachingSubject.Chemistry:
      return $localize`:@@staff.subjectChemistry:Chemistry`;
    case TeachingSubject.Biology:
      return $localize`:@@staff.subjectBiology:Biology`;
    case TeachingSubject.ComputerScience:
      return $localize`:@@staff.subjectComputerScience:Computer science`;
    case TeachingSubject.SocialStudies:
      return $localize`:@@staff.subjectSocialStudies:Social studies`;
    case TeachingSubject.Geography:
      return $localize`:@@staff.subjectGeography:Geography`;
    case TeachingSubject.History:
      return $localize`:@@staff.subjectHistory:History`;
    case TeachingSubject.Art:
      return $localize`:@@staff.subjectArt:Art`;
    case TeachingSubject.Music:
      return $localize`:@@staff.subjectMusic:Music`;
    case TeachingSubject.PhysicalEducation:
      return $localize`:@@staff.subjectPhysicalEducation:Physical education`;
    default:
      return '';
  }
}

/** Where a staff member stands today. */
export function employmentStatusLabel(status: StaffEmploymentStatus): string {
  switch (status) {
    case StaffEmploymentStatus.Active:
      return $localize`:@@staff.statusActive:Active`;
    case StaffEmploymentStatus.OnLeave:
      return $localize`:@@staff.statusOnLeave:On leave`;
    case StaffEmploymentStatus.Exited:
      return $localize`:@@staff.statusExited:Exited`;
  }
}

/** The worst standing of a staff member's recorded clearances. */
export function complianceLabel(compliance: StaffComplianceStatus): string {
  switch (compliance) {
    case StaffComplianceStatus.NotRecorded:
      return $localize`:@@staff.complianceNone:Not recorded`;
    case StaffComplianceStatus.Compliant:
      return $localize`:@@staff.complianceOk:Compliant`;
    case StaffComplianceStatus.ExpiringSoon:
      return $localize`:@@staff.complianceExpiring:Expiring soon`;
    case StaffComplianceStatus.Pending:
      return $localize`:@@staff.compliancePending:Pending`;
    case StaffComplianceStatus.NonCompliant:
      return $localize`:@@staff.complianceBad:Failed or expired`;
  }
}
