/** The longest unlock the server allows, in hours. Mirrors PeriodLock.MaxUnlockDuration. */
export const MAX_UNLOCK_HOURS = 72;

/** The reason length the server allows. Mirrors PeriodLock.ReasonMaxLength. */
export const REASON_MAX_LENGTH = 500;

/** The unlock window the server uses when none is given. Mirrors PeriodLock.DefaultUnlockDuration. */
export const DEFAULT_UNLOCK_HOURS = 24;

/** A calendar date as `yyyy-MM-dd`, from a `Date` built with local day parts. */
export function toDateKey(value: Date): string {
  const month = String(value.getMonth() + 1).padStart(2, '0');
  const day = String(value.getDate()).padStart(2, '0');
  return `${value.getFullYear()}-${month}-${day}`;
}

/**
 * A `yyyy-MM-dd` value from a date input as a `Date` at local midnight. The generated client sends a `Date` back as its
 * local `yyyy-MM-dd`, so the day is kept in every time zone (see academic-calendar.logic.ts).
 */
export function fromDateKey(value: string): Date | undefined {
  const match = /^(\d{4})-(\d{2})-(\d{2})$/.exec(value);
  return match ? new Date(Number(match[1]), Number(match[2]) - 1, Number(match[3])) : undefined;
}

/** A server calendar date (midnight UTC) as its own `yyyy-MM-dd` string, for a date input. */
export function apiDateToKey(value: Date | undefined): string {
  return value ? value.toISOString().slice(0, 10) : '';
}

/** True when moving the cutoff from `previous` to `next` reopens closed days (a backward move needs a reason). */
export function isBackwardMove(previous: string, next: string): boolean {
  return previous !== '' && next < previous;
}
