import { ChangeDetectionStrategy, Component, effect, ElementRef, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import { priceValidator } from '../../shared/validation/money-validators';
import { BillingCycle, ModuleCode, ModuleDto, PlanDto, PriceBookDto, PriceBooksClient, PriceDto, SetPriceCommand } from '../../web-api-client';

export interface PriceDialogData {
  readonly book: PriceBookDto;
  readonly plans: readonly PlanDto[];
  readonly paidModules: readonly ModuleDto[];
  /** The price to change: only its amount can change. None sets a price for any plan or module. */
  readonly price?: PriceDto;
}

/** Sets the price of a plan or a paid module for one billing cycle in a price book. Closes with true after a save. */
@Component({
  selector: 'app-price-dialog',
  imports: [ReactiveFormsModule, MatFormFieldModule, MatInputModule, MatSelectModule, FormDialogComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './price.dialog.html',
})
export class PriceDialog {
  private readonly client = inject(PriceBooksClient);
  private readonly toast = inject(ToastService);
  private readonly dialogRef = inject<MatDialogRef<PriceDialog, boolean>>(MatDialogRef);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  protected readonly data = inject<PriceDialogData>(MAT_DIALOG_DATA);
  protected readonly hint = `${this.data.book.countryCode} · ${this.data.book.currencyCode}`;

  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly cycles = [BillingCycle.Monthly, BillingCycle.Yearly];

  private readonly fixed = this.data.price !== undefined;

  readonly form = inject(FormBuilder).nonNullable.group({
    target: [{ value: this.data.price?.moduleCode ? 'module' : 'plan', disabled: this.fixed }],
    planCode: [{ value: this.data.price?.planCode ?? '', disabled: this.fixed }, [Validators.required]],
    moduleCode: [{ value: (this.data.price?.moduleCode ?? null) as ModuleCode | null, disabled: true }, [Validators.required]],
    billingCycle: [{ value: this.data.price?.billingCycle ?? BillingCycle.Monthly, disabled: this.fixed }, [Validators.required]],
    price: [this.data.price?.price ?? 0, [Validators.required, Validators.min(0), priceValidator]],
  });

  private readonly target = toSignal(this.form.controls.target.valueChanges, { initialValue: this.form.controls.target.value });
  protected readonly isPlan = () => this.target() === 'plan';

  constructor() {
    // A price is of a plan or of a module, never both: only the chosen one is checked.
    effect(() => {
      const isPlan = this.isPlan();
      if (this.fixed) {
        return;
      }
      const { planCode, moduleCode } = this.form.controls;
      (isPlan ? planCode : moduleCode).enable();
      (isPlan ? moduleCode : planCode).disable();
    });
  }

  protected save(): void {
    if (this.busy() || !readyToSave(this.form, this.host)) {
      return;
    }
    const value = this.form.getRawValue();
    const isPlan = value.target === 'plan';
    this.busy.set(true);
    this.errors.set([]);
    this.client
      .setPrice(
        this.data.book.id,
        new SetPriceCommand({
          priceBookId: this.data.book.id,
          planCode: isPlan ? value.planCode : undefined,
          moduleCode: isPlan ? undefined : (value.moduleCode ?? undefined),
          billingCycle: value.billingCycle,
          price: value.price,
        })
      )
      .subscribe({
        next: () => {
          this.toast.success($localize`:@@pricing.priceSaved:Price saved.`);
          this.dialogRef.close(true);
        },
        error: (error: unknown) => {
          this.busy.set(false);
          this.errors.set(problemMessages(error));
        },
      });
  }
}
