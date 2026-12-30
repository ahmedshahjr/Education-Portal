import { ShiftRoster, StaffAttendanceStatus } from '../../web-api-client';

export const ATTENDANCE_STATUSES: readonly StaffAttendanceStatus[] = [
  StaffAttendanceStatus.Present,
  StaffAttendanceStatus.Absent,
  StaffAttendanceStatus.Late,
  StaffAttendanceStatus.HalfDay,
  StaffAttendanceStatus.OnLeave,
];

/** The translated name of a shift roster. */
export function shiftLabel(value: unknown): string {
  switch (value) {
    case ShiftRoster.Morning:
      return $localize`:@@staffAttendance.shiftName.morning:Morning`;
    case ShiftRoster.Afternoon:
      return $localize`:@@staffAttendance.shiftName.afternoon:Afternoon`;
    case ShiftRoster.Night:
      return $localize`:@@staffAttendance.shiftName.night:Night`;
    case ShiftRoster.Rotating:
      return $localize`:@@staffAttendance.shiftName.rotating:Rotating`;
    default:
      return typeof value === 'string' ? value : '';
  }
}
