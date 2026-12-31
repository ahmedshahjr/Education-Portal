import { DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal, TemplateRef, viewChild } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { LocalDatePipe } from '../../core/i18n/local-date.pipe';
import { problemMessages } from '../../core/http/problem-details';
import { MODULE_CODES } from '../../core/modules/modules.service';
import { RightsService } from '../../core/rights/rights.service';
import { CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { DataTableCellContext, DataTableColumn, DataTableComponent, DataTableFilters } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { FORM_DIALOG } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import {
  AccessRight,
  CampusesClient,
  ConflictResolution,
  SyncClient,
  SyncConflictDto,
} from '../../web-api-client';
import { ResolveConflictDialog } from './resolve-conflict.dialog';
import { isResolved, resolutionOf } from './sync-conflicts.logic';
import { resolutionLabel, statusLabel } from './sync-conflicts.labels';

/** A conflict as the table shows it: its status text. */
type ConflictRow = Pick<SyncConflictDto, 'conflictId' | 'invoiceNumber' | 'receiptNumber' | 'excessAmount' | 'detectedAt'> & {
  readonly statusText: string;
};

/**
 * Sync status and conflicts of a campus (EDP-22, EDP-69). The header shows what the server reports about the campus's sync;
 * the conflict inbox lists the dual-payment conflicts the campus raised, with a detail panel that sets the two receipts and
 * the credit to 2150 Advance fee credit side by side. Resolving needs the Approve right on the campus and a note. The
 * server checks every request again.
 */
@Component({
  selector: 'app-sync-conflicts-page',
  imports: [
    DecimalPipe,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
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
  private readonly dialog = inject(MatDialog);
  private readonly toast = inject(ToastService);

  /** The campuses the user may see the inbox of (the View right in OfflineSync). */
  readonly campuses = signal<readonly CampusOption[]>([]);
  /** The campus whose inbox is shown. The inbox is campus-scoped, so one is always chosen. */
  readonly campusId = signal<string | null>(null);
  readonly conflicts = signal<readonly SyncConflictDto[] | null>(null);
  readonly loadError = signal<string | null>(null);
  /** The inbox opens on the conflicts that still wait for someone. */
  readonly columnFilters = signal<DataTableFilters>({ status: [statusLabel(false)] });
  readonly selectedId = signal<string | null>(null);
  protected readonly isResolvedConflict = isResolved;
  protected readonly resolutionOf = resolutionOf;

  /** The conflicts of the campus, with their status text. */
  readonly rows = computed<readonly ConflictRow[]>(() =>
    (this.conflicts() ?? []).map((conflict) => ({
      conflictId: conflict.conflictId,
      invoiceNumber: conflict.invoiceNumber,
      receiptNumber: conflict.receiptNumber,
      excessAmount: conflict.excessAmount,
      detectedAt: conflict.detectedAt,
      statusText: statusLabel(isResolved(conflict)),
    })),
  );

  readonly selected = computed<SyncConflictDto | null>(() => (this.conflicts() ?? []).find((c) => c.conflictId === this.selectedId()) ?? null);

  /** The Resolve button shows only for an open conflict, and only when the user may approve on this campus. */
  readonly canResolve = computed(() => {
    const campus = this.campusId();
    return campus !== null && this.rights.can(MODULE_CODES.offlineSync, AccessRight.Approve, campus);
  });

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
    { key: 'status', filter: true, header: $localize`:@@syncConflicts.colStatus:Status`, valueFn: (row) => row.statusText },
    { key: 'actions', header: $localize`:@@common.actions:Actions`, sortable: false, align: 'right', cell: this.detailsCell() },
  ]);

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
  }

  select(row: Pick<SyncConflictDto, 'conflictId'>): void {
    this.selectedId.set(row.conflictId);
  }

  protected resolutionText(resolution: ConflictResolution | undefined): string {
    return resolutionLabel(resolution);
  }

  /** Opens the resolve form; the inbox is read again when the conflict was settled. */
  protected resolve(conflict: SyncConflictDto): void {
    this.dialog
      .open<ResolveConflictDialog, SyncConflictDto, boolean>(ResolveConflictDialog, { ...FORM_DIALOG, data: conflict })
      .afterClosed()
      .subscribe((resolved) => {
        if (resolved) {
          this.toast.success($localize`:@@syncConflicts.resolved:Conflict resolved.`);
          this.load();
        }
      });
  }
}
