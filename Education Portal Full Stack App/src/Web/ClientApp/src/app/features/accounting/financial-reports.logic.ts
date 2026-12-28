/**
 * The calendar day of a date picked in the browser, as UTC midnight. The client sends a Date as an ISO timestamp, so a local midnight
 * in a zone east of UTC would reach the server as the day before (EDP-47).
 */
export function utcDay(picked: Date): Date {
  return new Date(Date.UTC(picked.getFullYear(), picked.getMonth(), picked.getDate()));
}

/** True when the end date is the same day as the start date or later, the rule the server applies to every period (ENG mirror). */
export function isPeriodOrdered(from: Date, to: Date): boolean {
  return utcDay(to).getTime() >= utcDay(from).getTime();
}
