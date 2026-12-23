/**
 * The calendar day of a date picked in the browser, as UTC midnight. The client sends a Date as an ISO timestamp, so a local midnight
 * in a zone east of UTC would reach the server as the day before (EDP-47).
 */
export function utcDay(picked: Date): Date {
  return new Date(Date.UTC(picked.getFullYear(), picked.getMonth(), picked.getDate()));
}
