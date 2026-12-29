import { TemplateRef } from '@angular/core';
import { DataTableCellContext, DataTableColumn } from '../../shared/components/data-table/data-table.component';

/** Draws the reason column with `cell`, so a long reason without spaces wraps inside its cell instead of stretching the table. */
export function withReasonCell<T extends { reason?: string }>(
  columns: readonly DataTableColumn<T>[],
  cell: TemplateRef<DataTableCellContext<{ reason?: string }>>
): DataTableColumn<T>[] {
  return columns.map((column) => (column.key === 'reason' ? { ...column, cell: cell as TemplateRef<DataTableCellContext<T>> } : column));
}
