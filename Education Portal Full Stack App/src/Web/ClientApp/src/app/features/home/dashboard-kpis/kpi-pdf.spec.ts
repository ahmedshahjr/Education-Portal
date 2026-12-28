import { describe, expect, it } from 'vitest';
import { kpiRowsToPdf } from './kpi-pdf';

describe('kpiRowsToPdf', () => {
  it('writes a PDF file with the title and the campus and period line', async () => {
    const blob = kpiRowsToPdf([['Card', 'Campus', 'Value'], ['Active students', 'All campuses', 42]], 'School dashboard', 'All campuses · All dates');

    expect(blob.type).toBe('application/pdf');
    const text = await blob.text();
    expect(text.startsWith('%PDF')).toBe(true);
    expect(text).toContain('School dashboard');
    expect(text).toContain('All campuses');
  });

  it('starts a new page when the table runs past the bottom of the first page', async () => {
    const rows: (string | number)[][] = [['Card', 'Campus', 'Value']];
    for (let i = 0; i < 80; i++) {
      rows.push([`Card ${i}`, 'Main campus', i]);
    }

    const text = await kpiRowsToPdf(rows, 'School dashboard', 'All campuses · All dates').text();

    expect(text.match(/\/Type \/Page(?!s)/g)?.length ?? 0).toBeGreaterThan(1);
  });

  it('keeps a money total with its currency code', async () => {
    const text = await kpiRowsToPdf([['Card', 'Campus', 'Value'], ['Fees collected', 'All campuses', 'AED 650.00']], 'School dashboard', 'All campuses · All dates').text();

    expect(text).toContain('AED 650.00');
  });
});
