/** Limits of a fee schedule, the same as the server's (FeeSchedule). The form checks them before any request is sent. */
export const FEE_SCHEDULE_ACADEMIC_YEAR_MAX_LENGTH = 9;
export const FEE_SCHEDULE_MIN_DUE_DAY = 1;
export const FEE_SCHEDULE_MAX_DUE_DAY = 28;
export const FEE_SCHEDULE_MAX_PERCENT = 100;

/**
 * The academic year after the given one, in the same form (2026-27 becomes 2027-28), or null when the year is not in that
 * form. Clone to Next Year copies the schedules to it (EDP-39).
 */
export function nextAcademicYear(year: string): string | null {
  const match = /^(\d{4})-(\d{2})$/.exec(year);
  if (match === null) {
    return null;
  }

  const start = Number(match[1]) + 1;
  return `${start}-${String((start + 1) % 100).padStart(2, '0')}`;
}
