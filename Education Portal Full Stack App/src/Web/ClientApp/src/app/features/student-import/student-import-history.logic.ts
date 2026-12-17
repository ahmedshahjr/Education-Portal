/** How a student import ended, as the API names it (the enum's name, never its number). */
export type ImportOutcome = 'Imported' | 'Refused';

/** One commit in the import history (api/StudentImports/batches). It names the campus by id, never a person. */
export interface ImportBatch {
  batchId: string;
  campusId: string;
  importedAt: string;
  totalRows: number;
  importedCount: number;
  errorCount: number;
  outcome: ImportOutcome;
}

/** A refused import has an error report to download; an imported one has nothing to report. */
export function hasErrorReport(batch: ImportBatch): boolean {
  return batch.outcome === 'Refused' && batch.errorCount > 0;
}
