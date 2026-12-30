import { ChangeDetectionStrategy, Component, computed, inject, signal, TemplateRef, viewChild } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { MODULE_CODES, ModulesService } from '../../core/modules/modules.service';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { ToastService } from '../../shared/services/toast.service';
import { sendFeeChange } from './fee-change';
import {
  AccountingClient,
  CreateFeeHeadCommand,
  FeeHeadDto,
  FeeHeadsClient,
  FeeTaxClassification,
  LedgerAccountDto,
  UpdateFeeHeadCommand,
} from '../../web-api-client';
import { FEE_HEAD_CODE_MAX_LENGTH, FEE_HEAD_NAME_MAX_LENGTH, taxClassificationLabel } from './fee-heads.logic';

/**
 * Fee heads of the school (EDP-39): the list of tuition, lab, uniform and other heads, and a form that adds one. The server
 * checks every rule again; the form mirrors its limits first.
 */
@Component({
  selector: 'app-fee-heads-page',
  imports: [ReactiveFormsModule, MatButtonModule, MatCardModule, MatFormFieldModule, MatInputModule, MatSelectModule, DataTableComponent, EmptyStateComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './fee-heads.page.html',
  styleUrl: './fee-heads.page.css',
})
export class FeeHeadsPage {
  private readonly heads = inject(FeeHeadsClient);
  private readonly formBuilder = inject(FormBuilder);
  private readonly toast = inject(ToastService);
  private readonly accounting = inject(AccountingClient);
  private readonly modules = inject(ModulesService);

  readonly rows = signal<readonly FeeHeadDto[] | null>(null);

  /** The active posting accounts a fee head can be linked to (EDP-39). */
  readonly accounts = signal<readonly LedgerAccountDto[]>([]);
  protected readonly loadError = signal<string | null>(null);
  protected readonly saving = signal(false);

  /** The fee head being edited, if any (EDP-39). Its code never changes, so only the name and tax are edited. */
  protected readonly editing = signal<FeeHeadDto | null>(null);

  private readonly statusCell = viewChild.required<TemplateRef<DataTableCellContext<FeeHeadDto>>>('statusCell');
  private readonly actionsCell = viewChild.required<TemplateRef<DataTableCellContext<FeeHeadDto>>>('actionsCell');

  protected readonly columns = computed<DataTableColumn<FeeHeadDto>[]>(() => [
    { key: 'code', header: $localize`:@@fees.head.code:Code`, valueFn: (h) => h.code, sortable: true },
    { key: 'name', header: $localize`:@@fees.head.name:Name`, valueFn: (h) => h.name, sortable: true },
    { key: 'tax', filter: true, header: $localize`:@@fees.head.tax:Tax`, valueFn: (h) => taxClassificationLabel(h.taxClassification) },
    { key: 'ledger', filter: true, header: $localize`:@@fees.head.ledger:Linked GL account`, valueFn: (h) => h.ledgerAccountCode ?? '' },
    { key: 'status', filter: true, header: $localize`:@@fees.head.status:Status`, valueFn: (h) => this.statusLabel(h), sortable: true, cell: this.statusCell() },
    { key: 'actions', header: $localize`:@@fees.head.actions:Actions`, sortable: false, cell: this.actionsCell() },
  ]);

  /** The form that adds a fee head, or edits the one being edited. Its limits are the server's. */
  readonly form = this.formBuilder.nonNullable.group({
    code: ['', [Validators.required, Validators.maxLength(FEE_HEAD_CODE_MAX_LENGTH)]],
    name: ['', [Validators.required, Validators.maxLength(FEE_HEAD_NAME_MAX_LENGTH)]],
    taxClassification: [FeeTaxClassification.ZeroRated as FeeTaxClassification, Validators.required],
    ledgerAccountId: [''],
  });

  protected readonly taxOptions = Object.values(FeeTaxClassification);
  protected readonly maxCode = FEE_HEAD_CODE_MAX_LENGTH;
  protected readonly maxName = FEE_HEAD_NAME_MAX_LENGTH;
  protected readonly taxLabel = taxClassificationLabel;

  /** Active or Inactive, in the page's language. */
  protected statusLabel(head: FeeHeadDto): string {
    return head.isActive ? $localize`:@@fees.head.active:Active` : $localize`:@@fees.head.inactive:Inactive`;
  }

  constructor() {
    this.load();
    this.loadAccounts();
  }

  /** A school without the Accounting module has no accounts to link, so none are asked for. */
  private loadAccounts(): void {
    if (!this.modules.isEnabled(MODULE_CODES.accounting)) {
      return;
    }
    this.accounting.getAccounts(undefined).subscribe({
      next: (list) => this.accounts.set(list.filter((a) => a.isActive && a.isPostingLeaf && !a.isSystemControl)),
      error: (error: unknown) => this.toast.error(error),
    });
  }

  /** The account of the form's choice, or undefined for none. */
  private selectedLedgerAccount(value: string): string | undefined {
    return value === '' ? undefined : value;
  }

  protected load(): void {
    this.loadError.set(null);
    this.heads.getFeeHeads().subscribe({
      next: (list) => this.rows.set(list),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  /** Loads the fee head into the form. Its code never changes, so it is read only while editing. */
  protected startEdit(head: FeeHeadDto): void {
    this.editing.set(head);
    this.form.reset({ code: head.code, name: head.name, taxClassification: head.taxClassification, ledgerAccountId: head.ledgerAccountId ?? '' });
    this.form.controls.code.disable();
  }

  protected cancelEdit(): void {
    this.editing.set(null);
    this.form.controls.code.enable();
    this.form.reset({ code: '', name: '', taxClassification: FeeTaxClassification.ZeroRated, ledgerAccountId: '' });
  }

  /** Saves the name and tax of the fee head being edited. */
  protected saveEdit(): void {
    const head = this.editing();
    if (head === null || this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    this.updateHead(
      head,
      value.name,
      value.taxClassification,
      head.isActive,
      this.selectedLedgerAccount(value.ledgerAccountId),
      $localize`:@@fees.head.updated:The fee head is saved.`,
      () => this.cancelEdit(),
    );
  }

  /** Deactivates an active fee head, or activates an inactive one. A fee head is never deleted (EDP-39). */
  protected toggleActive(head: FeeHeadDto): void {
    const message = head.isActive
      ? $localize`:@@fees.head.deactivated:The fee head is deactivated.`
      : $localize`:@@fees.head.activated:The fee head is active again.`;
    this.updateHead(head, head.name, head.taxClassification, !head.isActive, head.ledgerAccountId, message, () => undefined);
  }

  /** Sends one change to a fee head and reloads the list after it is saved. */
  private updateHead(
    head: FeeHeadDto,
    name: string,
    taxClassification: FeeTaxClassification,
    isActive: boolean,
    ledgerAccountId: string | undefined,
    message: string,
    onSuccess: () => void,
  ): void {
    sendFeeChange(
      this.heads.updateFeeHead(head.id, new UpdateFeeHeadCommand({ feeHeadId: head.id, name, taxClassification, isActive, ledgerAccountId })),
      this.saving,
      this.toast,
      message,
      () => {
        onSuccess();
        this.load();
      },
    );
  }

  add(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    this.saving.set(true);
    this.heads
      .createFeeHead(
        new CreateFeeHeadCommand({
          code: value.code,
          name: value.name,
          taxClassification: value.taxClassification,
          ledgerAccountId: this.selectedLedgerAccount(value.ledgerAccountId),
        }),
      )
      .subscribe({
        next: () => {
          this.saving.set(false);
          this.form.reset({ code: '', name: '', taxClassification: FeeTaxClassification.ZeroRated, ledgerAccountId: '' });
          this.toast.success($localize`:@@fees.head.added:The fee head is added.`);
          this.load();
        },
        error: (error: unknown) => {
          this.saving.set(false);
          this.toast.error(error);
        },
      });
  }
}
