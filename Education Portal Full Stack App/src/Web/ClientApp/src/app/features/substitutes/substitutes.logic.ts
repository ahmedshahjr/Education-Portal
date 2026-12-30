import { ISubstitutionPeriodDto, SubstitutionStatus } from '../../web-api-client';
import { dateKey, fromApiTime } from '../academic-calendar/academic-calendar.logic';
import { apiDateToKey } from '../data-locks/data-locks.logic';

/** The longest range the server lists at once (EDP-60). Mirrors GetSubstitutionPeriodsQuery.MaxRangeDays. */
export const MAX_RANGE_DAYS = 62;

/** The longest reason for a cancellation. Mirrors SubstituteAssignment.CancelReasonMaxLength. */
export const CANCEL_REASON_MAX_LENGTH = 500;

/** A calendar date key (yyyy-MM-dd) as a local date at midnight, for the API and the datepicker. */
export function localDateFromKey(key: string): Date {
  const [year, month, day] = key.split('-').map(Number);
  return new Date(year, month - 1, day);
}

/** Today plus `days`, as a calendar date key. */
export function keyAfter(days: number, today: Date = new Date()): string {
  return dateKey(new Date(today.getFullYear(), today.getMonth(), today.getDate() + days));
}

/**
 * Why a date range cannot be searched, or null when it can. The same rules as the server: the end is on or after the start,
 * and the range is shorter than MAX_RANGE_DAYS days.
 */
export function rangeError(from: string, to: string): 'required' | 'order' | 'tooLong' | null {
  if (!from || !to) {
    return 'required';
  }

  const days = (localDateFromKey(to).getTime() - localDateFromKey(from).getTime()) / 86_400_000;
  if (days < 0) {
    return 'order';
  }

  return days >= MAX_RANGE_DAYS ? 'tooLong' : null;
}

/** The status of a lesson on a date, in the page's language. */
export function statusLabel(status: SubstitutionStatus): string {
  switch (status) {
    case SubstitutionStatus.Covered:
      return $localize`:@@substitutes.statusCovered:Covered`;
    case SubstitutionStatus.Cancelled:
      return $localize`:@@substitutes.statusCancelled:Cancelled`;
    default:
      return $localize`:@@substitutes.statusUncovered:Uncovered`;
  }
}

/** How a lesson on a date is named to the user, such as "Math, 2026-12-28, 09:00 - 10:00". */
export function lessonName(lesson: Pick<ISubstitutionPeriodDto, 'courseName' | 'date' | 'start' | 'end'>): string {
  return `${lesson.courseName}, ${apiDateToKey(lesson.date)}, ${fromApiTime(lesson.start)} - ${fromApiTime(lesson.end)}`;
}
