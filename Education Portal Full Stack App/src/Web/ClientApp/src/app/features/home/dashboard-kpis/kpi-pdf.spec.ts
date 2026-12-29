import { describe, expect, it } from 'vitest';
import { kpiRowsToPdf } from './kpi-pdf';
import type { TextImage } from './kpi-pdf-text-image';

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

  it('draws Arabic and Urdu text as pictures and keeps Latin text as text', async () => {
    const drawn: string[] = [];
    // A 1x1 PNG stands in for the browser's canvas, which the test environment does not have.
    const picture: TextImage = (text) => {
      drawn.push(text);
      return {
        data: 'data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR4nGNgYGD4DwABBAEAX+XDSwAAAABJRU5ErkJggg==',
        widthMm: 20,
        heightMm: 5,
        ascentMm: 4,
      };
    };

    const text = await kpiRowsToPdf([['Card', 'Campus', 'Value'], ['فعال طلبہ', 'Main campus', 42]], 'اسکول ڈیش بورڈ', 'Main campus', picture).text();

    expect(drawn).toEqual(['اسکول ڈیش بورڈ', 'فعال طلبہ']);
    expect(text).toContain('/Image');
    expect(text).toContain('Main campus');
  });
});
