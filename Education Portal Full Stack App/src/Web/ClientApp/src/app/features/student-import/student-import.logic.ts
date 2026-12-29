/** The largest file the import accepts (StudentImportColumns.MaximumFileBytes on the server). */
export const IMPORT_MAX_FILE_BYTES = 5 * 1024 * 1024;

/** One problem found in a row of the file (StudentImportRowError on the server). */
export interface ImportRowError {
  rowNumber: number;
  column: string;
  message: string;
}

/** The result of checking a file without saving it (StudentImportPreviewDto on the server). */
export interface ImportPreview {
  totalRows: number;
  validRows: number;
  errors: ImportRowError[];
}

/** What is wrong with a chosen file before it is sent, or null when it can be sent. */
export type ImportFileProblem = 'type' | 'empty' | 'size';

/**
 * The client's twin of the server's file checks: the file must be an .xlsx workbook, not empty and at most 5 MB. The
 * server checks the same things again and then every row.
 */
export function importFileProblem(file: { name: string; size: number }): ImportFileProblem | null {
  if (!file.name.toLowerCase().endsWith('.xlsx')) {
    return 'type';
  }

  if (file.size === 0) {
    return 'empty';
  }

  return file.size > IMPORT_MAX_FILE_BYTES ? 'size' : null;
}

/** The import can be committed only when the preview found no error and at least one valid row. */
export function canCommitImport(preview: ImportPreview | null, campusId: string): boolean {
  return preview !== null && campusId.length > 0 && preview.errors.length === 0 && preview.validRows > 0;
}

/** A CSV cell, quoted. A cell a spreadsheet would read as a formula starts with an apostrophe (SEC-INPUT). */
const csvCell = (value: string | number): string => {
  const text = String(value);
  const safe = /^[=+\-@\t\r]/.test(text) ? `'${text}` : text;
  return `"${safe.replaceAll('"', '""')}"`;
};

/** The preview's row problems as a CSV file for Excel: row, column and problem, never the cell values. */
export function importErrorsCsv(header: readonly string[], errors: readonly ImportRowError[]): string {
  const lines = [header, ...errors.map((e) => [e.rowNumber, e.column, e.message])];
  return '\uFEFF' + lines.map((line) => line.map(csvCell).join(',')).join('\r\n') + '\r\n';
}
