import { KpiCardDto } from '../../../web-api-client';

/** A CSV cell. Text that a spreadsheet could run as a formula is prefixed with an apostrophe (CSV injection). */
export function csvCell(value: string | number): string {
  let text = String(value);
  if (/^[=+\-@\t\r]/.test(text)) {
    text = `'${text}`;
  }
  return /[",\r\n]/.test(text) ? `"${text.replace(/"/g, '""')}"` : text;
}

/** The cards as CSV rows: one row per card total, then one per campus, so the export matches the screen. */
export function kpiCardsToCsv(cards: readonly KpiCardDto[], label: (card: KpiCardDto) => string, allCampuses: string): string {
  const rows: (string | number)[][] = [['Card', 'Campus', 'Value']];
  for (const card of cards) {
    rows.push([label(card), allCampuses, card.value]);
    for (const campus of card.byCampus) {
      rows.push([label(card), campus.campusName, campus.value]);
    }
  }
  return rows.map((row) => row.map(csvCell).join(',')).join('\r\n');
}
