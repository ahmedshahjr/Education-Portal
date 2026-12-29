import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { AttendanceRegisterApi } from './attendance-register.api';
import { dateKey, fromApiDate } from '../academic-calendar/academic-calendar.logic';
import { AttendanceCorrectionDto, AttendanceLockChangeDto } from '../../web-api-client';

/** Columns the dialog leaves out: it shows one register, and its title already names the section and the day. */
const NAMED_IN_TITLE: readonly string[] = ['campus', 'section', 'date'];

const withoutNamed = <T>(columns: readonly DataTableColumn<T>[]) => columns.filter((column) => !NAMED_IN_TITLE.includes(column.key));

/** What the audit dialog shows: one saved register, identified by its section and day. */
export interface AttendanceAuditDialogData {
  readonly sectionId: string;
  readonly sectionName: string;
  /** The day of the register as yyyy-MM-dd. */
  readonly date: string;
  /** The columns of the correction log and the lock history, the same ones the page shows. */
  readonly correctionColumns: readonly DataTableColumn<AttendanceCorrectionDto>[];
  readonly lockColumns: readonly DataTableColumn<AttendanceLockChangeDto>[];
}

/**
 * The audit of one saved register (EDP-34): every correction made to its marks and every lock or unlock of it, with the
 * reasons. Read only. The server answers only for the campuses the user may see.
 */
@Component({
  selector: 'app-attendance-audit-dialog',
  imports: [MatDialogModule, MatButtonModule, DataTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './attendance-audit-dialog.component.html',
  styleUrl: './attendance-audit-dialog.component.css',
})
export class AttendanceAuditDialogComponent implements OnInit {
  private readonly api = inject(AttendanceRegisterApi);
  protected readonly data = inject<AttendanceAuditDialogData>(MAT_DIALOG_DATA);
  protected readonly dialogRef = inject<MatDialogRef<AttendanceAuditDialogComponent>>(MatDialogRef);

  protected readonly correctionColumns = withoutNamed(this.data.correctionColumns);
  protected readonly lockColumns = withoutNamed(this.data.lockColumns);

  protected readonly corrections = signal<readonly AttendanceCorrectionDto[] | null>(null);
  protected readonly locks = signal<readonly AttendanceLockChangeDto[] | null>(null);

  /** The lock changes of this day only; the section's history is kept for every day. */
  protected readonly dayLocks = computed(() => (this.locks() ?? []).filter((row) => dateKey(fromApiDate(row.date)) === this.data.date));

  ngOnInit(): void {
    this.api.listCorrections(this.data.sectionId, this.data.date, this.data.date).subscribe({
      next: (rows) => this.corrections.set(rows),
      error: () => this.corrections.set([]),
    });
    this.api.listLockHistory(this.data.sectionId).subscribe({
      next: (rows) => this.locks.set(rows),
      error: () => this.locks.set([]),
    });
  }
}
