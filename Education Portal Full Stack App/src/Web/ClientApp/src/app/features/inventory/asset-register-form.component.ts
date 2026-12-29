import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { AbstractControl, FormBuilder, FormControl, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { provideNativeDateAdapter } from '@angular/material/core';
import { submitChange } from '../../shared/forms/submit-change';
import { ToastService } from '../../shared/services/toast.service';
import { InventoryClient, RegisterInventoryUnitCommand } from '../../web-api-client';
import { ASSET_CATEGORY_MAX_LENGTH, ASSET_NAME_MAX_LENGTH, PURCHASE_COST_MAX, SERIAL_NUMBER_MAX_LENGTH } from './inventory.logic';

/** The warranty cannot end before the purchase: both dates are local midnight, so a plain comparison is exact. */
function warrantyNotBeforePurchase(control: AbstractControl): ValidationErrors | null {
  const bought = control.parent?.get('purchasedOn')?.value as Date | null | undefined;
  const warranty = control.value as Date | null;
  return bought && warranty && warranty < bought ? { warrantyBeforePurchase: true } : null;
}

/** Registers an asset on a campus (EDP-68). The limits mirror the server's. */
@Component({
  selector: 'app-asset-register-form',
  imports: [ReactiveFormsModule, MatButtonModule, MatDatepickerModule, MatFormFieldModule, MatInputModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  providers: [provideNativeDateAdapter()],
  templateUrl: './asset-register-form.component.html',
  styleUrl: './inventory.page.css',
})
export class AssetRegisterFormComponent {
  private readonly inventory = inject(InventoryClient);
  private readonly formBuilder = inject(FormBuilder);
  private readonly toast = inject(ToastService);

  /** The campus the asset is registered on. */
  readonly campusId = input.required<string>();
  /** The asset register changed: whoever lists it must read it again. */
  readonly changed = output<void>();
  protected readonly saving = signal(false);

  /** The register form. The limits are the server's, so a too-long value is shown in the field. */
  readonly registerForm = this.formBuilder.nonNullable.group({
    serialNumber: ['', [Validators.required, Validators.maxLength(SERIAL_NUMBER_MAX_LENGTH)]],
    name: ['', [Validators.required, Validators.maxLength(ASSET_NAME_MAX_LENGTH)]],
    category: ['', [Validators.required, Validators.maxLength(ASSET_CATEGORY_MAX_LENGTH)]],
    purchaseCost: new FormControl<number | null>(null, [Validators.min(0), Validators.max(PURCHASE_COST_MAX)]),
    purchasedOn: new FormControl<Date | null>(null),
    warrantyExpiresOn: new FormControl<Date | null>(null, [warrantyNotBeforePurchase]),
  });

  protected readonly maxSerial = SERIAL_NUMBER_MAX_LENGTH;
  protected readonly maxName = ASSET_NAME_MAX_LENGTH;
  protected readonly maxCategory = ASSET_CATEGORY_MAX_LENGTH;
  protected readonly maxPurchaseCost = PURCHASE_COST_MAX;

  register(): void {
    if (this.registerForm.invalid) {
      this.registerForm.markAllAsTouched();
      return;
    }

    const value = this.registerForm.getRawValue();
    submitChange(this.inventory.register(new RegisterInventoryUnitCommand({
        campusId: this.campusId(),
        serialNumber: value.serialNumber,
        name: value.name,
        category: value.category,
        purchaseCost: value.purchaseCost ?? undefined,
        purchasedOn: value.purchasedOn ?? undefined,
        warrantyExpiresOn: value.warrantyExpiresOn ?? undefined,
      })), {
      saving: this.saving,
      toast: this.toast,
      success: $localize`:@@inventory.registered:The asset is registered.`,
      done: () => {
        this.registerForm.reset();
        this.changed.emit();
      },
    });
  }
}
