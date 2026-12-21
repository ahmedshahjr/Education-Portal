import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { ToastService } from '../../shared/services/toast.service';
import { RightsService } from '../../core/rights/rights.service';
import {
  AccessRight,
  CreateFeeHeadCommand,
  FeeHeadDto,
  FeeHeadsClient,
  FeeTaxClassification,
  ModuleCode,
  UpdateFeeHeadCommand,
} from '../../web-api-client';

/** The tax classifications a fee head can carry, in the order the form shows them. */
export const TAX_CLASSIFICATIONS: readonly FeeTaxClassification[] = [
  FeeTaxClassification.StandardRated,
  FeeTaxClassification.ZeroRated,
  FeeTaxClassification.Exempt,
];

/**
 * The school's fee heads (Fees module, EDP-39): a list, a form to add one, and a switch to deactivate or reactivate it.
 * The server decides what the user may do; the buttons only follow the user's rights.
 */
@Component({
  selector: 'app-fee-heads-page',
  imports: [ReactiveFormsModule, MatButtonModule, MatCardModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  templateUrl: './fee-heads.page.html',
  styleUrl: './fee-heads.page.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FeeHeadsPage {
  private readonly client = inject(FeeHeadsClient);
  private readonly rights = inject(RightsService);
  private readonly toast = inject(ToastService);
  private readonly fb = inject(FormBuilder);

  protected readonly taxClassifications = TAX_CLASSIFICATIONS;
  protected readonly feeHeads = signal<readonly FeeHeadDto[]>([]);
  protected readonly busy = signal(false);
  protected readonly canCreate = computed(() => this.rights.can(ModuleCode.Fees, AccessRight.Create));
  protected readonly canEdit = computed(() => this.rights.can(ModuleCode.Fees, AccessRight.Edit));

  protected readonly form = this.fb.nonNullable.group({
    code: ['', [Validators.required, Validators.maxLength(20)]],
    name: ['', [Validators.required, Validators.maxLength(100)]],
    taxClassification: [FeeTaxClassification.StandardRated, [Validators.required]],
  });

  constructor() {
    this.load();
  }

  protected load(): void {
    this.client.getFeeHeads().subscribe({
      next: (heads) => this.feeHeads.set(heads),
      error: (error: unknown) => this.toast.error(error),
    });
  }

  protected add(): void {
    if (this.form.invalid || this.busy()) {
      this.form.markAllAsTouched();
      return;
    }
    const value = this.form.getRawValue();
    const command = new CreateFeeHeadCommand({
      code: value.code.trim(),
      name: value.name.trim(),
      taxClassification: value.taxClassification,
    });
    this.busy.set(true);
    this.client.createFeeHead(command).subscribe({
      next: () => {
        this.busy.set(false);
        this.form.reset({ code: '', name: '', taxClassification: FeeTaxClassification.StandardRated });
        this.load();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.toast.error(error);
      },
    });
  }

  protected taxLabel(tax: FeeTaxClassification): string {
    switch (tax) {
      case FeeTaxClassification.StandardRated:
        return $localize`:@@feeHeads.tax.standard:Standard rated`;
      case FeeTaxClassification.ZeroRated:
        return $localize`:@@feeHeads.tax.zero:Zero rated`;
      case FeeTaxClassification.Exempt:
        return $localize`:@@feeHeads.tax.exempt:Exempt`;
    }
  }

  protected toggleActive(head: FeeHeadDto): void {
    this.busy.set(true);
    const command = new UpdateFeeHeadCommand({
      name: head.name,
      taxClassification: head.taxClassification,
      isActive: !head.isActive,
    });
    this.client.updateFeeHead(head.id, command).subscribe({
      next: () => {
        this.busy.set(false);
        this.load();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.toast.error(error);
      },
    });
  }
}
