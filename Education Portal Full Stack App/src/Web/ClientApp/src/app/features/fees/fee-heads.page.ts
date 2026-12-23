import { ChangeDetectionStrategy, Component, computed, inject, signal, TemplateRef, viewChild } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { ToastService } from '../../shared/services/toast.service';
import { CreateFeeHeadCommand, FeeHeadDto, FeeHeadsClient, FeeTaxClassification, UpdateFeeHeadCommand } from '../../web-api-client';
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

  readonly rows = signal<readonly FeeHeadDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly saving = signal(false);

  /** The fee head being edited, if any (EDP-39). Its code never changes, so only the name and tax are edited. */
  protected readonly editing = signal<FeeHeadDto | null>(null);

  private readonly statusCell = viewChild.required<TemplateRef<DataTableCellContext<FeeHeadDto>>>('statusCell');
  private readonly actionsCell = viewChild.required<TemplateRef<DataTableCellContext<FeeHeadDto>>>('actionsCell');

  protected readonly columns = computed<DataTableColumn<FeeHeadDto>[]>(() => [
    { key: 'code', header: $localize`:@@fees.head.code:Code`, valueFn: (h) => h.code, sortable: true },
    { key: 'name', header: $localize`:@@fees.head.name:Name`, valueFn: (h) => h.name, sortable: true },
    { key: 'tax', header: $localize`:@@fees.head.tax:Tax`, valueFn: (h) => taxClassificationLabel(h.taxClassification) },
    { key: 'status', header: $localize`:@@fees.head.status:Status`, valueFn: (h) => this.statusLabel(h), sortable: true, cell: this.statusCell() },
    { key: 'actions', header: $localize`:@@fees.head.actions:Actions`, sortable: false, cell: this.actionsCell() },
  ]);

  /** The form that edits the name and tax of the fee head being edited. Its limits are the server's. */
  readonly editForm = this.formBuilder.nonNullable.group({
    name: ['', [Validators.required, Validators.maxLength(FEE_HEAD_NAME_MAX_LENGTH)]],
    taxClassification: [FeeTaxClassification.ZeroRated as FeeTaxClassification, Validators.required],
  });

  /** The form that adds a fee head. Its limits are the server's. */
  readonly form = this.formBuilder.nonNullable.group({
    code: ['', [Validators.required, Validators.maxLength(FEE_HEAD_CODE_MAX_LENGTH)]],
    name: ['', [Validators.required, Validators.maxLength(FEE_HEAD_NAME_MAX_LENGTH)]],
    taxClassification: [FeeTaxClassification.ZeroRated as FeeTaxClassification, Validators.required],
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
  }

  protected load(): void {
    this.loadError.set(null);
    this.heads.getFeeHeads().subscribe({
      next: (list) => this.rows.set(list),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  /** Opens the edit form with the fee head's current name and tax. */
  protected startEdit(head: FeeHeadDto): void {
    this.editing.set(head);
    this.editForm.reset({ name: head.name, taxClassification: head.taxClassification });
  }

  protected cancelEdit(): void {
    this.editing.set(null);
  }

  /** Saves the name and tax of the fee head being edited. */
  protected saveEdit(): void {
    const head = this.editing();
    if (head === null || this.editForm.invalid) {
      this.editForm.markAllAsTouched();
      return;
    }

    const value = this.editForm.getRawValue();
    this.saving.set(true);
    this.heads
      .updateFeeHead(head.id, new UpdateFeeHeadCommand({ feeHeadId: head.id, name: value.name, taxClassification: value.taxClassification, isActive: head.isActive }))
      .subscribe({
        next: () => {
          this.saving.set(false);
          this.editing.set(null);
          this.toast.success($localize`:@@fees.head.updated:The fee head is saved.`);
          this.load();
        },
        error: (error: unknown) => {
          this.saving.set(false);
          this.toast.error(error);
        },
      });
  }

  /** Deactivates an active fee head, or activates an inactive one. A fee head is never deleted (EDP-39). */
  protected toggleActive(head: FeeHeadDto): void {
    this.saving.set(true);
    this.heads
      .updateFeeHead(head.id, new UpdateFeeHeadCommand({ feeHeadId: head.id, name: head.name, taxClassification: head.taxClassification, isActive: !head.isActive }))
      .subscribe({
        next: () => {
          this.saving.set(false);
          this.toast.success(head.isActive ? $localize`:@@fees.head.deactivated:The fee head is deactivated.` : $localize`:@@fees.head.activated:The fee head is active again.`);
          this.load();
        },
        error: (error: unknown) => {
          this.saving.set(false);
          this.toast.error(error);
        },
      });
  }

  add(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    this.saving.set(true);
    this.heads.createFeeHead(new CreateFeeHeadCommand({ code: value.code, name: value.name, taxClassification: value.taxClassification })).subscribe({
      next: () => {
        this.saving.set(false);
        this.form.reset({ code: '', name: '', taxClassification: FeeTaxClassification.ZeroRated });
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
