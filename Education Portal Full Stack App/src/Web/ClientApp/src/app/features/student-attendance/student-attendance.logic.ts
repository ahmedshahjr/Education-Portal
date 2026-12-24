import { AttendanceStatus, MyAttendanceDayDto } from '../../web-api-client';
import { dateKey, fromApiDate } from '../academic-calendar/academic-calendar.logic';

/** One square of the month calendar: a day of the month with the attendance rows recorded on it, or a blank before the 1st. */
export interface CalendarCell {
  /** The day of the month, or null for a blank square. */
  readonly day: number | null;
  /** The rows saved for that day (one per course), empty when none was saved. */
  readonly rows: readonly MyAttendanceDayDto[];
}

/**
 * The squares of the month calendar, starting on Monday, as whole weeks (the last week is padded with blanks). A day with
 * rows gets them, so a student sees which days were recorded and how. Calendar dates are matched by their local day, never
 * by a time zone conversion (see `dateKey`).
 */
export function buildCalendarCells(monthStart: Date, days: readonly MyAttendanceDayDto[]): CalendarCell[] {
  const rowsByDay = new Map<string, MyAttendanceDayDto[]>();
  for (const row of days) {
    const key = dateKey(fromApiDate(row.date));
    rowsByDay.set(key, [...(rowsByDay.get(key) ?? []), row]);
  }

  const daysInMonth = new Date(monthStart.getFullYear(), monthStart.getMonth() + 1, 0).getDate();
  // Monday is the first column: Sunday (getDay 0) goes last.
  const leadingBlanks = (monthStart.getDay() + 6) % 7;
  const cells: CalendarCell[] = [];
  for (let i = 0; i < leadingBlanks; i++) {
    cells.push({ day: null, rows: [] });
  }
  for (let day = 1; day <= daysInMonth; day++) {
    const key = dateKey(new Date(monthStart.getFullYear(), monthStart.getMonth(), day));
    cells.push({ day, rows: rowsByDay.get(key) ?? [] });
  }
  while (cells.length % 7 !== 0) {
    cells.push({ day: null, rows: [] });
  }
  return cells;
}

/** The screen's name for an attendance status (the same texts as the rest of the portal). */
export function attendanceStatusLabel(status: MyAttendanceDayDto['status']): string {
  switch (status) {
    case AttendanceStatus.Present:
      return $localize`:@@studentAttendance.present:Present`;
    case AttendanceStatus.Absent:
      return $localize`:@@studentAttendance.absent:Absent`;
    case AttendanceStatus.Late:
      return $localize`:@@studentAttendance.late:Late`;
    case AttendanceStatus.Excused:
      return $localize`:@@studentAttendance.excused:Excused`;
    case AttendanceStatus.HalfDay:
      return $localize`:@@studentAttendance.halfDay:Half day`;
    default:
      return '';
  }
}
