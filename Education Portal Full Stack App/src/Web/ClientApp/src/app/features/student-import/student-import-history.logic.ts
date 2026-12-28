import { dayNumber } from '../../shared/validation/date-validators';

/** How a student import ended, as the API names it (the enum's name, never its number). */
export type ImportOutcome = 'Imported' | 'Refused';

/** One commit in the import history (api/StudentImports/batches). It names the campus by id, and its uploader by name. */
export interface ImportBatch {
  batchId: string;
  campusId: string;
  importedAt: string;
  totalRows: number;
  importedCount: number;
  errorCount: number;
  outcome: ImportOutcome;
  uploadedBy: string | null;
}

/** The filters of the history: a campus, an outcome and an imported-date range. Blank means no filter. */
export interface ImportHistoryFilter {
  campusId: string;
  outcome: ImportOutcome | '';
  importedFrom: Date | null;
  importedTo: Date | null;
}

/** A refused import has an error report to download; an imported one has nothing to report. */
export function hasErrorReport(batch: ImportBatch): boolean {
  return batch.outcome === 'Refused' && batch.errorCount > 0;
}

/** The end day must not be before the start day (the server's DateRangeInvalid). A blank date is not a range problem. */
export function isImportRangeValid(from: Date | null, to: Date | null): boolean {
  return !from || !to || dayNumber(to) >= dayNumber(from);
}
