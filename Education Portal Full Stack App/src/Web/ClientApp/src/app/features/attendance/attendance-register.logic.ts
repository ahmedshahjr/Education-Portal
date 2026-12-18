import { AbstractControl, ValidationErrors } from '@angular/forms';
import { AttendanceStatus } from '../../web-api-client';
import { dateKey } from '../academic-calendar/academic-calendar.logic';

/** The statuses a student can have in a register, in the order the roll shows them. */
export const ATTENDANCE_STATUSES: readonly AttendanceStatus[] = [
  AttendanceStatus.Present,
  AttendanceStatus.Absent,
  AttendanceStatus.Late,
  AttendanceStatus.Excused,
  AttendanceStatus.HalfDay,
];

/** The longest remark a student can have. Mirrors `AttendanceMark.RemarksMaxLength` on the server (EDP-33). */
export const REMARKS_MAX_LENGTH = 500;

/** The longest reason for a correction. Mirrors `AttendanceCorrectionAudit.ReasonMaxLength` on the server (EDP-34). */
export const AttendanceCorrectionReasonMaxLength = 500;

/** The name of a status, in the page's language. */
export function attendanceStatusLabel(status: AttendanceStatus): string {
  switch (status) {
    case AttendanceStatus.Present:
      return $localize`:@@attendance.statusPresent:Present`;
    case AttendanceStatus.Absent:
      return $localize`:@@attendance.statusAbsent:Absent`;
    case AttendanceStatus.Late:
      return $localize`:@@attendance.statusLate:Late`;
    case AttendanceStatus.Excused:
      return $localize`:@@attendance.statusExcused:Excused`;
    case AttendanceStatus.HalfDay:
      return $localize`:@@attendance.statusHalfDay:Half day`;
  }
}

/** The counts of a set of statuses, with the attendance percentage the server computes (EDP-33). Null when no day is counted. */
export function countStatuses(statuses: readonly AttendanceStatus[]) {
  const count = (status: AttendanceStatus) => statuses.filter((s) => s === status).length;
  const present = count(AttendanceStatus.Present);
  const absent = count(AttendanceStatus.Absent);
  const late = count(AttendanceStatus.Late);
  const excused = count(AttendanceStatus.Excused);
  const halfDay = count(AttendanceStatus.HalfDay);
  const counted = present + absent + late + halfDay;
  const percentage = counted === 0 ? null : Math.round(((present + late + halfDay * 0.5) * 1000) / counted) / 10;
  return { present, absent, late, excused, halfDay, percentage };
}

/** The date of today as the form's `yyyy-MM-dd`, the newest day a register can be opened for. */
export function todayKey(now: Date = new Date()): string {
  return dateKey(now);
}

/** Mirrors the server rule that a register is never saved for a future date (EDP-33). `yyyy-MM-dd` compares as text. */
export function isFutureDate(value: string, now: Date = new Date()): boolean {
  return value.length > 0 && value > todayKey(now);
}

/** The form rule for the date: a register is never opened or saved for a future day (the server refuses it too). */
export function notInFutureValidator(control: AbstractControl): ValidationErrors | null {
  return isFutureDate(control.value ?? '') ? { futureDate: true } : null;
}
