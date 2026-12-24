import { KpiCardDto, KpiMoneyCardDto } from '../../../web-api-client';

/** A CSV cell. Text that a spreadsheet could run as a formula is prefixed with an apostrophe (CSV injection). */
export function csvCell(value: string | number): string {
  let text = String(value);
  if (/^[=+\-@\t\r]/.test(text)) {
    text = `'${text}`;
  }
  return /[",\r\n]/.test(text) ? `"${text.replace(/"/g, '""')}"` : text;
}

/**
 * The cards as table rows: one row per card total, then one per campus, then one per currency of each money card, so the
 * export matches the screen. The first row is the header. A money total is written as its currency code and amount, never
 * summed across currencies.
 */
export function kpiRows(
  cards: readonly KpiCardDto[],
  label: (card: { key: string }) => string,
  allCampuses: string,
  moneyCards: readonly KpiMoneyCardDto[] = [],
): (string | number)[][] {
  const rows: (string | number)[][] = [['Card', 'Campus', 'Value']];
  for (const card of cards) {
    rows.push([label(card), allCampuses, card.value]);
    for (const campus of card.byCampus) {
      rows.push([label(card), campus.campusName, campus.value]);
    }
  }
  for (const card of moneyCards) {
    for (const total of card.totals) {
      rows.push([label(card), allCampuses, `${total.currencyCode} ${total.amount.toFixed(2)}`]);
    }
  }
  return rows;
}

/** The cards as CSV text, one line per row from `kpiRows`. */
export function kpiCardsToCsv(
  cards: readonly KpiCardDto[],
  label: (card: { key: string }) => string,
  allCampuses: string,
  moneyCards: readonly KpiMoneyCardDto[] = [],
): string {
  return kpiRows(cards, label, allCampuses, moneyCards)
    .map((row) => row.map(csvCell).join(','))
    .join('\r\n');
}
