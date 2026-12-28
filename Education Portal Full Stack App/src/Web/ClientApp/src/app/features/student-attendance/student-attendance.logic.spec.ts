import { describe, expect, it } from 'vitest';
import { AttendanceStatus, MyAttendanceDayDto } from '../../web-api-client';
import { buildCalendarCells } from './student-attendance.logic';

const row = (date: string, status: AttendanceStatus): MyAttendanceDayDto =>
  ({ date: new Date(`${date}T00:00:00Z`), sectionId: 'section', sectionName: 'A', status }) as MyAttendanceDayDto;

describe('buildCalendarCells', () => {
  it('starts the month on its weekday, Monday first, and pads to whole weeks', () => {
    // 1 November 2026 is a Sunday, so six blanks come before it (Monday first).
    const cells = buildCalendarCells(new Date(2026, 10, 1), []);

    expect(cells.slice(0, 6).every((cell) => cell.day === null)).toBe(true);
    expect(cells[6].day).toBe(1);
    expect(cells.length % 7).toBe(0);
    expect(cells.filter((cell) => cell.day !== null)).toHaveLength(30);
  });

  it('puts each saved row on its own day, one per course', () => {
    const cells = buildCalendarCells(new Date(2026, 10, 1), [
      row('2026-11-05', AttendanceStatus.Present),
      row('2026-11-05', AttendanceStatus.Absent),
    ]);

    const fifth = cells.find((cell) => cell.day === 5);
    expect(fifth?.rows.map((r) => r.status)).toEqual([AttendanceStatus.Present, AttendanceStatus.Absent]);
    expect(cells.find((cell) => cell.day === 6)?.rows).toEqual([]);
  });
});
