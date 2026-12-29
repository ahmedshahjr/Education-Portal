import { jsPDF } from 'jspdf';
import { drawTextImage, needsTextImage, TextImage } from './kpi-pdf-text-image';

const MARGIN_MM = 15;
const LINE_MM = 5;
const COLUMN_WIDTHS_MM = [95, 50, 40];

/**
 * A PDF of the dashboard table (EDP-50): a title, a line naming the campus and period, then the rows from `kpiRows`. It is built
 * in the browser from the figures already on screen, so nothing is sent to a server. A money total keeps its currency code.
 */
export function kpiRowsToPdf(
  rows: readonly (string | number)[][],
  title: string,
  subtitle: string,
  textImage: TextImage = drawTextImage,
): Blob {
  const doc = new jsPDF({ unit: 'mm', format: 'a4' });
  const pageHeight = doc.internal.pageSize.getHeight();
  const width = COLUMN_WIDTHS_MM.reduce((sum, w) => sum + w, 0);
  let y = MARGIN_MM;

  // The built-in PDF fonts have Latin letters only. Text in another script (Arabic, Urdu) is drawn by the browser, which
  // shapes it and orders it right to left, and is placed as a picture.
  const lines = (text: string, maxWidth: number): string[] =>
    needsTextImage(text) ? [text] : (doc.splitTextToSize(text, maxWidth) as string[]);
  const write = (text: string, x: number, top: number, maxWidth: number, sizePt: number, bold: boolean): void => {
    const image = needsTextImage(text) ? textImage(text, sizePt, bold, maxWidth) : null;
    if (image) {
      doc.addImage(image.data, 'PNG', x, top - image.ascentMm, image.widthMm, image.heightMm);
      return;
    }
    doc.setFont('helvetica', bold ? 'bold' : 'normal');
    doc.setFontSize(sizePt);
    doc.text(text, x, top);
  };

  write(title, MARGIN_MM, y, width, 16, true);
  y += 9;

  doc.setFontSize(10);
  for (const line of lines(subtitle, width)) {
    write(line, MARGIN_MM, y, width, 10, false);
    y += LINE_MM;
  }
  y += 3;

  const drawRow = (cells: readonly (string | number)[], bold: boolean): void => {
    doc.setFont('helvetica', bold ? 'bold' : 'normal');
    doc.setFontSize(10);
    const wrapped = cells.map((cell, i) => lines(String(cell), COLUMN_WIDTHS_MM[i] - 2));
    const height = Math.max(...wrapped.map((cellLines) => cellLines.length)) * LINE_MM + 2;
    if (y + height > pageHeight - MARGIN_MM) {
      doc.addPage();
      y = MARGIN_MM;
    }
    let x = MARGIN_MM;
    wrapped.forEach((cellLines, i) => {
      cellLines.forEach((line, n) => write(line, x, y + LINE_MM * (n + 1), COLUMN_WIDTHS_MM[i] - 2, 10, bold));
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
