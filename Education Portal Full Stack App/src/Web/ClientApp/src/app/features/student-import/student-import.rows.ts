import { readSheet } from 'read-excel-file/browser';
import { ALL_IMPORT_COLUMNS, ImportColumn, REQUIRED_IMPORT_COLUMNS } from './student-import.columns';

/** One data row of the first sheet: its sheet row number and its cells as text (blank cells are absent). */
export interface ImportRow {
  rowNumber: number;
  cells: Partial<Record<ImportColumn, string>>;
}

/** The file could not be read as a workbook, or its header is missing a required column, or it has no data rows. */
export class ImportFileError extends Error {
  constructor(
    readonly reason: 'unreadable' | 'noRows' | 'columnMissing' | 'tooManyRows',
    readonly column: string = '',
  ) {
    super(reason);
  }
}

/**
 * Reads the first sheet of an .xlsx file into rows, as the server's ClosedXmlStudentWorkbook does: the header row names
 * the columns (case ignored), blank rows are skipped, a date cell becomes yyyy-MM-dd, a number becomes its digits. The
 * file-level refusals are raised as ImportFileError with the same meaning as on the server.
 */
export async function readImportRows(file: File): Promise<ImportRow[]> {
  let sheet: unknown[][];
  try {
    sheet = (await readSheet(file)) as unknown[][];
  } catch {
    throw new ImportFileError('unreadable');
  }

  const header = sheet[0] ?? [];
  const columnIndexes = new Map<ImportColumn, number>();
  header.forEach((value, index) => {
    const name = cellText(value)?.trim();
    const column = ALL_IMPORT_COLUMNS.find((c) => c.toLowerCase() === name?.toLowerCase());
    if (column && !columnIndexes.has(column)) {
      columnIndexes.set(column, index);
    }
  });

  for (const required of REQUIRED_IMPORT_COLUMNS) {
    if (!columnIndexes.has(required)) {
      throw new ImportFileError('columnMissing', required);
    }
  }

  const rows: ImportRow[] = [];
  for (let index = 1; index < sheet.length; index++) {
    const source = sheet[index];
    const cells: Partial<Record<ImportColumn, string>> = {};
    for (const [column, position] of columnIndexes) {
      const text = cellText(source[position]);
      if (text !== undefined && text.trim() !== '') {
        cells[column] = text.trim();
      }
    }

    // A row with no value at all is a gap in the sheet, not a student.
    if (Object.keys(cells).length > 0) {
      rows.push({ rowNumber: index + 1, cells });
    }
  }

  if (rows.length === 0) {
    throw new ImportFileError('noRows');
  }

  return rows;
}

/** Text of one cell: a date as yyyy-MM-dd (UTC, as the reader gives it), a number as digits, the rest as it is. */
function cellText(value: unknown): string | undefined {
  if (value === null || value === undefined) {
    return undefined;
  }
  if (value instanceof Date) {
    return isoDate(value);
  }
  if (typeof value === 'number') {
    return String(value);
  }
  return String(value);
}

/** The UTC calendar date of a Date as yyyy-MM-dd. */
export function isoDate(value: Date): string {
  const year = String(value.getUTCFullYear()).padStart(4, '0');
  const month = String(value.getUTCMonth() + 1).padStart(2, '0');
  const day = String(value.getUTCDate()).padStart(2, '0');
  return `${year}-${month}-${day}`;
}

