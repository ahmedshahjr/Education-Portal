/**
 * A yyyy-mm-dd filter date as UTC midnight. The client sends a Date as an ISO timestamp, so a local midnight in a zone east of UTC
 * would reach the server as the day before (EDP-46). The UTC form keeps the day the user picked.
 */
export function utcDateOrUndefined(text: string): Date | undefined {
  const match = /^(\d{4})-(\d{2})-(\d{2})$/.exec(text);
  if (!match) {
    return undefined;
  }
  return new Date(Date.UTC(Number(match[1]), Number(match[2]) - 1, Number(match[3])));
}

