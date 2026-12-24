import { DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal, TemplateRef, viewChild } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { Observable } from 'rxjs';
import { LocalDatePipe } from '../../core/i18n/local-date.pipe';
import { problemMessages } from '../../core/http/problem-details';
import { MODULE_CODES } from '../../core/modules/modules.service';
import { RightsService } from '../../core/rights/rights.service';
import { CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { ToastService } from '../../shared/services/toast.service';
import {
  AccessRight,
  CampusesClient,
  ConflictResolution,
  ResolveSyncConflictCommand,
  SyncClient,
  SyncConflictDto,
  SyncDirection,
  SyncStatusDto,
  SyncBatchSummaryDto,
} from '../../web-api-client';
import { ConflictStatusFilter, isResolved, RESOLUTION_NOTE_MAX_LENGTH, resolutionNoteValidator, resolutionOf } from './sync-conflicts.logic';
import { directionLabel, resolutionLabel, statusLabel } from './sync-conflicts.labels';

/** One logged sync call as the status table shows it. */
type BatchRow = {
  readonly at: Date;
  readonly direction: string;
  readonly operationCount: number;
  readonly appliedCount: number;
  readonly conflictCount: number;
  readonly rejectedCount: number;
};

/** A conflict as the table shows it: its status text. */
type ConflictRow = Pick<SyncConflictDto, 'conflictId' | 'invoiceNumber' | 'receiptNumber' | 'excessAmount' | 'detectedAt'> & {
  readonly statusText: string;
};

/**
 * Sync status and conflicts of a campus (EDP-22, EDP-69). The header shows what the server reports about the campus's sync;
 * the conflict inbox lists the dual-payment conflicts the campus raised, with a detail panel that sets the two receipts and
 * the credit to 2150 Advance fee credit side by side. Resolving needs the Approve right on the campus and a note. The
 * server checks every request again; the form mirrors its limits first.
 */
@Component({
  selector: 'app-sync-conflicts-page',
  imports: [
    DecimalPipe,
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    LocalDatePipe,
    DataTableComponent,
    EmptyStateComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './sync-conflicts.page.html',
  styleUrl: './sync-conflicts.page.css',
})
export class SyncConflictsPage {
  private readonly sync = inject(SyncClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly rights = inject(RightsService);
  private readonly formBuilder = inject(FormBuilder);
  private readonly toast = inject(ToastService);

  /** The campuses the user may see the inbox of (the View right in OfflineSync). */
  readonly campuses = signal<readonly CampusOption[]>([]);
  /** The campus whose inbox is shown. The inbox is campus-scoped, so one is always chosen. */
  readonly campusId = signal<string | null>(null);
  readonly conflicts = signal<readonly SyncConflictDto[] | null>(null);
  /** The campus's sync status from the batch log; null until it loads. */
  readonly status = signal<SyncStatusDto | null>(null);
  readonly statusError = signal<string | null>(null);
  readonly loadError = signal<string | null>(null);
  readonly statusFilter = signal<ConflictStatusFilter>('open');
  readonly selectedId = signal<string | null>(null);
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly maxNote = RESOLUTION_NOTE_MAX_LENGTH;
  protected readonly isResolvedConflict = isResolved;
  protected readonly resolutionOf = resolutionOf;
  protected readonly resolutions: readonly ConflictResolution[] = [
    ConflictResolution.KeepCloudVersion,
    ConflictResolution.KeepCampusVersion,
    ConflictResolution.MarkResolved,
  ];

  /** The conflicts the status filter shows, with their status text. */
  readonly rows = computed<readonly ConflictRow[]>(() => {
    const wantResolved = this.statusFilter() === 'resolved';
    return (this.conflicts() ?? [])
      .filter((conflict) => isResolved(conflict) === wantResolved)
      .map((conflict) => ({
        conflictId: conflict.conflictId,
        invoiceNumber: conflict.invoiceNumber,
        receiptNumber: conflict.receiptNumber,
        excessAmount: conflict.excessAmount,
        detectedAt: conflict.detectedAt,
        statusText: statusLabel(isResolved(conflict)),
      }));
  });

  readonly selected = computed<SyncConflictDto | null>(() => (this.conflicts() ?? []).find((c) => c.conflictId === this.selectedId()) ?? null);

  /** The resolve form shows only for an open conflict, and only when the user may approve on this campus. */
  readonly canResolve = computed(() => {
    const campus = this.campusId();
    return campus !== null && this.rights.can(MODULE_CODES.offlineSync, AccessRight.Approve, campus);
  });

  /** The recent batches, newest first. */
  readonly batchRows = computed<readonly BatchRow[]>(() =>
    (this.status()?.recentBatches ?? []).map((batch: SyncBatchSummaryDto) => ({
      at: batch.at,
      direction: directionLabel(batch.direction),
      operationCount: batch.operationCount,
      appliedCount: batch.appliedCount,
      conflictCount: batch.conflictCount,
      rejectedCount: batch.rejectedCount,
    }))
  );

  private readonly batchAtCell = viewChild.required<TemplateRef<DataTableCellContext<BatchRow>>>('batchAtCell');

  protected readonly batchColumns = computed<DataTableColumn<BatchRow>[]>(() => [
    {
      key: 'at',
      header: $localize`:@@syncConflicts.colBatchAt:When`,
      valueFn: (row) => row.at.toISOString(),
      cell: this.batchAtCell(),
    },
    { key: 'direction', header: $localize`:@@syncConflicts.colBatchDirection:Direction`, valueFn: (row) => row.direction },
    { key: 'operations', header: $localize`:@@syncConflicts.colBatchOperations:Operations`, align: 'right', valueFn: (row) => String(row.operationCount) },
    { key: 'applied', header: $localize`:@@syncConflicts.colBatchApplied:Applied`, align: 'right', valueFn: (row) => String(row.appliedCount) },
    { key: 'conflicts', header: $localize`:@@syncConflicts.colBatchConflicts:Conflicts`, align: 'right', valueFn: (row) => String(row.conflictCount) },
    { key: 'rejected', header: $localize`:@@syncConflicts.colBatchRejected:Refused`, align: 'right', valueFn: (row) => String(row.rejectedCount) },
  ]);

  private readonly detectedCell = viewChild.required<TemplateRef<DataTableCellContext<ConflictRow>>>('detectedCell');
  private readonly excessCell = viewChild.required<TemplateRef<DataTableCellContext<ConflictRow>>>('excessCell');
  private readonly detailsCell = viewChild.required<TemplateRef<DataTableCellContext<ConflictRow>>>('detailsCell');

  protected readonly columns = computed<DataTableColumn<ConflictRow>[]>(() => [
    {
      key: 'detected',
      header: $localize`:@@syncConflicts.colDetected:Detected`,
      valueFn: (row) => row.detectedAt.toISOString(),
      cell: this.detectedCell(),
    },
    { key: 'invoice', header: $localize`:@@syncConflicts.colInvoice:Invoice`, valueFn: (row) => row.invoiceNumber },
    { key: 'receipt', header: $localize`:@@syncConflicts.colReceipt:Receipt`, valueFn: (row) => row.receiptNumber },
    {
      key: 'excess',
      header: $localize`:@@syncConflicts.colExcess:Excess credited`,
      align: 'right',
      valueFn: (row) => String(row.excessAmount),
      cell: this.excessCell(),
    },
    { key: 'status', header: $localize`:@@syncConflicts.colStatus:Status`, valueFn: (row) => row.statusText },
    { key: 'actions', header: $localize`:@@common.actions:Actions`, sortable: false, align: 'right', cell: this.detailsCell() },
  ]);

  /** The resolve form: the resolution (required) and the note (required, at most 500 characters). */
  readonly resolveForm = this.formBuilder.nonNullable.group({
    resolution: ['' as ConflictResolution | '', [Validators.required]],
    note: ['', [resolutionNoteValidator]],
  });

  constructor() {
    this.campusesClient.getCampuses().subscribe({
      next: (campuses) => {
        const visible = campuses.filter((campus) => this.rights.can(MODULE_CODES.offlineSync, AccessRight.View, campus.id));
        this.campuses.set(visible.map((campus) => ({ id: campus.id, name: campus.name })));
        if (visible.length === 1) {
          this.selectCampus(visible[0].id);
        }
      },
      error: () => this.campuses.set([]),
    });
  }

  selectCampus(id: string | null): void {
    this.campusId.set(id);
    this.selectedId.set(null);
    this.load();
  }

  load(): void {
    const campus = this.campusId();
    if (!campus) {
      this.conflicts.set(null);
      return;
    }
    this.loadError.set(null);
    this.sync.getSyncConflicts(campus).subscribe({
      next: (conflicts) => this.conflicts.set(conflicts),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
    this.sync.getSyncStatus(campus).subscribe({
      next: (status) => {
        this.statusError.set(null);
        this.status.set(status);
      },
      error: (error: unknown) => {
        this.status.set(null);
        this.statusError.set(problemMessages(error)[0]);
      },
    });
  }

  select(row: Pick<SyncConflictDto, 'conflictId'>): void {
    this.errors.set([]);
    this.resolveForm.reset({ resolution: '', note: '' });
    this.selectedId.set(row.conflictId);
  }

  protected resolutionText(resolution: ConflictResolution | undefined): string {
    return resolutionLabel(resolution);
  }

  protected submitResolution(): void {
    const conflict = this.selected();
    if (!conflict || isResolved(conflict) || !this.canResolve()) {
      return;
    }
    if (this.resolveForm.invalid) {
      this.resolveForm.markAllAsTouched();
      return;
    }
    const value = this.resolveForm.getRawValue();
    if (value.resolution === '') {
      return;
    }
    const request = new ResolveSyncConflictCommand({
      conflictId: conflict.conflictId,
      resolution: value.resolution,
      reason: value.note.trim(),
    });
    this.run(
      this.sync.resolveSyncConflict(conflict.conflictId, request),
      $localize`:@@syncConflicts.resolved:Conflict resolved.`,
      () => this.resolveForm.reset({ resolution: '', note: '' })
    );
  }

  private run(request: Observable<unknown>, done: string, after?: () => void): void {
    this.busy.set(true);
    this.errors.set([]);
    request.subscribe({
      next: () => {
        this.busy.set(false);
        this.toast.success(done);
        after?.();
        this.load();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
