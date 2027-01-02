import { ChangeDetectionStrategy, Component, computed, inject, signal, TemplateRef, viewChild } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { problemMessages } from '../../core/http/problem-details';
import { RightsService } from '../../core/rights/rights.service';
import { AppIconComponent } from '../../shared/components/app-icon/app-icon.component';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { FORM_DIALOG } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import { sendFeeChange } from './fee-change';
import { AccessRight, FeeHeadDto, FeeHeadsClient, ModuleCode, UpdateFeeHeadCommand } from '../../web-api-client';
import { FeeHeadFormData, FeeHeadFormDialog } from './fee-head-form.dialog';
import { taxClassificationLabel } from './fee-heads.logic';
import { CreateFabComponent } from '../../shared/components/create-fab/create-fab.component';

/**
 * Fee heads of the school (EDP-39): the list of tuition, lab, uniform and other heads. Adding and editing one open a
 * dialog. A fee head is never deleted, only deactivated.
 */
@Component({
  selector: 'app-fee-heads-page',
  imports: [MatButtonModule, MatCardModule, AppIconComponent, DataTableComponent, EmptyStateComponent,
    CreateFabComponent,],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './fee-heads.page.html',
  styleUrl: './fee-heads.page.css',
})
export class FeeHeadsPage {
  protected readonly fabModule = ModuleCode.Fees;
  private readonly heads = inject(FeeHeadsClient);
  private readonly dialog = inject(MatDialog);
  private readonly rights = inject(RightsService);
  private readonly toast = inject(ToastService);

  /** What the user may do; the server checks it again. */
  protected readonly canAdd = computed(() => this.rights.can(ModuleCode.Fees, AccessRight.Create));
  protected readonly canEdit = computed(() => this.rights.can(ModuleCode.Fees, AccessRight.Edit));

  readonly rows = signal<readonly FeeHeadDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly saving = signal(false);

  private readonly statusCell = viewChild.required<TemplateRef<DataTableCellContext<FeeHeadDto>>>('statusCell');
  private readonly actionsCell = viewChild.required<TemplateRef<DataTableCellContext<FeeHeadDto>>>('actionsCell');

  protected readonly columns = computed<DataTableColumn<FeeHeadDto>[]>(() => [
    { key: 'code', header: $localize`:@@fees.head.code:Code`, valueFn: (h) => h.code, sortable: true },
    { key: 'name', header: $localize`:@@fees.head.name:Name`, valueFn: (h) => h.name, sortable: true },
    { key: 'tax', filter: true, header: $localize`:@@fees.head.tax:Tax`, valueFn: (h) => taxClassificationLabel(h.taxClassification) },
    { key: 'ledger', filter: true, header: $localize`:@@fees.head.ledger:Linked general ledger account`, valueFn: (h) => h.ledgerAccountCode ?? '' },
    { key: 'status', filter: true, header: $localize`:@@fees.head.status:Status`, valueFn: (h) => this.statusLabel(h), sortable: true, cell: this.statusCell() },
    { key: 'actions', header: $localize`:@@fees.head.actions:Actions`, sortable: false, cell: this.actionsCell() },
  ]);

  /** Active or Inactive, in the page's language. */
  protected statusLabel(head: FeeHeadDto): string {
    return head.isActive ? $localize`:@@fees.head.active:Active` : $localize`:@@fees.head.inactive:Inactive`;
  }

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loadError.set(null);
    this.heads.getFeeHeads().subscribe({
      next: (list) => this.rows.set(list),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  /** Opens the dialog that adds a fee head, or edits the given one. */
  protected openForm(head: FeeHeadDto | null): void {
    this.dialog
      .open<FeeHeadFormDialog, FeeHeadFormData, boolean>(FeeHeadFormDialog, { ...FORM_DIALOG, data: { head } })
      .afterClosed()
      .subscribe((saved) => {
        if (saved) {
          this.load();
        }
      });
  }

  protected editLabel(head: FeeHeadDto): string {
    return $localize`:@@fees.head.editLabel:Edit ${head.name}:name:`;
  }

  /** Deactivates an active fee head, or activates an inactive one. A fee head is never deleted (EDP-39). */
  protected toggleActive(head: FeeHeadDto): void {
    const message = head.isActive
      ? $localize`:@@fees.head.deactivated:The fee head is deactivated.`
      : $localize`:@@fees.head.activated:The fee head is active again.`;
    sendFeeChange(
      this.heads.updateFeeHead(
        head.id,
        new UpdateFeeHeadCommand({
          feeHeadId: head.id,
          name: head.name,
          taxClassification: head.taxClassification,
          isActive: !head.isActive,
          ledgerAccountId: head.ledgerAccountId,
        }),
      ),
      this.saving,
      this.toast,
      message,
      () => this.load(),
    );
  }
}
