import { jsPDF } from 'jspdf';

const MARGIN_MM = 15;
const LINE_MM = 5;
const COLUMN_WIDTHS_MM = [95, 50, 40];

/**
 * A PDF of the dashboard table (EDP-50): a title, a line naming the campus and period, then the rows from `kpiRows`. It is built
 * in the browser from the figures already on screen, so nothing is sent to a server. A money total keeps its currency code.
 */
export function kpiRowsToPdf(rows: readonly (string | number)[][], title: string, subtitle: string): Blob {
  const doc = new jsPDF({ unit: 'mm', format: 'a4' });
  const pageHeight = doc.internal.pageSize.getHeight();
  const width = COLUMN_WIDTHS_MM.reduce((sum, w) => sum + w, 0);
  let y = MARGIN_MM;

  doc.setFont('helvetica', 'bold');
  doc.setFontSize(16);
  doc.text(title, MARGIN_MM, y);
  y += 9;

  doc.setFont('helvetica', 'normal');
  doc.setFontSize(10);
  for (const line of doc.splitTextToSize(subtitle, width) as string[]) {
    doc.text(line, MARGIN_MM, y);
    y += LINE_MM;
  }
  y += 3;

  const drawRow = (cells: readonly (string | number)[], bold: boolean): void => {
    doc.setFont('helvetica', bold ? 'bold' : 'normal');
    const wrapped = cells.map((cell, i) => doc.splitTextToSize(String(cell), COLUMN_WIDTHS_MM[i] - 2) as string[]);
    const height = Math.max(...wrapped.map((lines) => lines.length)) * LINE_MM + 2;
    if (y + height > pageHeight - MARGIN_MM) {
      doc.addPage();
      y = MARGIN_MM;
    }
    let x = MARGIN_MM;
    wrapped.forEach((lines, i) => {
      doc.text(lines, x, y + LINE_MM);
      x += COLUMN_WIDTHS_MM[i];
    });
    y += height;
  };

  const [header, ...body] = rows;
  if (header) {
    drawRow(header, true);
  }
  for (const row of body) {
    drawRow(row, false);
  }
  return doc.output('blob');
}
