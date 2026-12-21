import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { ToastService } from '../../shared/services/toast.service';
import { CreateFeeHeadCommand, FeeHeadDto, FeeHeadsClient, FeeTaxClassification } from '../../web-api-client';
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

  protected readonly columns: DataTableColumn<FeeHeadDto>[] = [
    { key: 'code', header: $localize`:@@fees.head.code:Code`, valueFn: (h) => h.code, sortable: true },
    { key: 'name', header: $localize`:@@fees.head.name:Name`, valueFn: (h) => h.name, sortable: true },
    { key: 'tax', header: $localize`:@@fees.head.tax:Tax`, valueFn: (h) => taxClassificationLabel(h.taxClassification) },
    { key: 'active', header: $localize`:@@fees.head.active:Active`, valueFn: (h) => (h.isActive ? $localize`:@@fees.head.yes:Yes` : $localize`:@@fees.head.no:No`) },
  ];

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
