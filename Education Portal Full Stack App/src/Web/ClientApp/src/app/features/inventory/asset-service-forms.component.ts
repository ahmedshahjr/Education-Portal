import { ChangeDetectionStrategy, Component, computed, inject, input, output, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { ToastService } from '../../shared/services/toast.service';
import { InventoryClient, InventoryStatus, InventoryUnitDto, RetireInventoryUnitCommand } from '../../web-api-client';
import { RETIRE_REASON_MAX_LENGTH } from './inventory.logic';
import { submitAssetChange } from './submit-asset-change';

/** Returns a repaired asset to service, or retires one for disposal (EDP-68). */
@Component({
  selector: 'app-asset-service-forms',
  imports: [ReactiveFormsModule, MatButtonModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './asset-service-forms.component.html',
  styleUrl: './inventory.page.css',
})
export class AssetServiceFormsComponent {
  private readonly inventory = inject(InventoryClient);
  private readonly formBuilder = inject(FormBuilder);
  private readonly toast = inject(ToastService);

  /** The assets of the campus. */
  readonly units = input.required<readonly InventoryUnitDto[]>();
  /** The asset register changed: whoever lists it must read it again. */
  readonly changed = output<void>();
  protected readonly saving = signal(false);

  /** Assets in maintenance can be marked repaired; any asset not issued or retired can be retired for disposal. */
  protected readonly inMaintenance = computed(() => this.units().filter((u) => u.status === InventoryStatus.Maintenance));
  readonly retirable = computed(() => this.units().filter((u) => u.status === InventoryStatus.Available || u.status === InventoryStatus.Maintenance));

  /** The maintenance form: an asset in maintenance that is now repaired. */
  readonly maintenanceForm = this.formBuilder.nonNullable.group({
    unitId: ['', Validators.required],
  });

  /** The disposal form: an asset that is retired for good (write-off or disposal). */
  readonly retireForm = this.formBuilder.nonNullable.group({
    unitId: ['', Validators.required],
    reason: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(RETIRE_REASON_MAX_LENGTH)]],
  });

  protected readonly maxRetireReason = RETIRE_REASON_MAX_LENGTH;

  finishMaintenance(): void {
    if (this.maintenanceForm.invalid) {
      this.maintenanceForm.markAllAsTouched();
      return;
    }

    const unitId = this.maintenanceForm.getRawValue().unitId;
    submitAssetChange(this.inventory.finishMaintenance(unitId), {
      saving: this.saving,
      toast: this.toast,
      success: $localize`:@@inventory.maintenanceDone:The asset is repaired and available.`,
      done: () => {
        this.maintenanceForm.reset({ unitId: '' });
        this.changed.emit();
      },
    });
  }

  retire(): void {
    if (this.retireForm.invalid) {
      this.retireForm.markAllAsTouched();
      return;
    }

    const { unitId, reason } = this.retireForm.getRawValue();
    submitAssetChange(this.inventory.retire(unitId, new RetireInventoryUnitCommand({ unitId, reason })), {
      saving: this.saving,
      toast: this.toast,
      success: $localize`:@@inventory.retired:The asset is retired.`,
      done: () => {
        this.retireForm.reset({ unitId: '', reason: '' });
        this.changed.emit();
      },
    });
  }
}
