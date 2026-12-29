import { ChangeDetectionStrategy, Component, computed, inject, input, output, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { ToastService } from '../../shared/services/toast.service';
import { InventoryClient, InventoryStatus, InventoryUnitDto, IssueAssetCustodyCommand, ReturnAssetCustodyCommand, UserDetailsDto, WriteOffIssuedInventoryUnitCommand } from '../../web-api-client';
import { CONDITION_MAX_LENGTH, WRITE_OFF_REASON_MAX_LENGTH } from './inventory.logic';
import { submitAssetChange } from './submit-asset-change';

/** Hands an asset to a staff member, takes it back, or writes off one that is still held (EDP-68). */
@Component({
  selector: 'app-asset-custody-forms',
  imports: [ReactiveFormsModule, MatButtonModule, MatCheckboxModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './asset-custody-forms.component.html',
  styleUrl: './inventory.page.css',
})
export class AssetCustodyFormsComponent {
  private readonly inventory = inject(InventoryClient);
  private readonly formBuilder = inject(FormBuilder);
  private readonly toast = inject(ToastService);

  /** The assets of the campus. */
  readonly units = input.required<readonly InventoryUnitDto[]>();
  /** The staff an asset can be handed to. */
  readonly people = input.required<readonly UserDetailsDto[]>();
  /** The asset register changed: whoever lists it must read it again. */
  readonly changed = output<void>();
  protected readonly saving = signal(false);

  /** Available assets can be issued; issued ones can be returned or written off. */
  protected readonly available = computed(() => this.units().filter((u) => u.status === InventoryStatus.Available));
  protected readonly issued = computed(() => this.units().filter((u) => u.status === InventoryStatus.Issued));

  /** The issue form: an available asset, the staff member's id and the condition at handover. */
  readonly issueForm = this.formBuilder.nonNullable.group({
    unitId: ['', Validators.required],
    holderId: ['', Validators.required],
    issueCondition: ['', [Validators.required, Validators.maxLength(CONDITION_MAX_LENGTH)]],
  });

  /** The return form: an issued asset, the inspection result and whether it needs a repair. */
  protected readonly returnForm = this.formBuilder.nonNullable.group({
    unitId: ['', Validators.required],
    returnCondition: ['', [Validators.maxLength(CONDITION_MAX_LENGTH)]],
    needsRepair: [false],
  });

  /** Writing off an asset that is still held: the holder's custody closes with this reason. The reason is mandatory. */
  readonly writeOffForm = this.formBuilder.nonNullable.group({
    unitId: ['', Validators.required],
    reason: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(WRITE_OFF_REASON_MAX_LENGTH)]],
  });

  protected readonly maxCondition = CONDITION_MAX_LENGTH;
  protected readonly maxWriteOffReason = WRITE_OFF_REASON_MAX_LENGTH;

  issue(): void {
    if (this.issueForm.invalid) {
      this.issueForm.markAllAsTouched();
      return;
    }

    const value = this.issueForm.getRawValue();
    submitAssetChange(this.inventory.issue(value.unitId, new IssueAssetCustodyCommand({ holderId: value.holderId, issueCondition: value.issueCondition })), {
      saving: this.saving,
      toast: this.toast,
      success: $localize`:@@inventory.issued:The asset is handed over.`,
      done: () => {
        this.issueForm.reset();
        this.changed.emit();
      },
    });
  }

  protected returnAsset(): void {
    if (this.returnForm.invalid) {
      this.returnForm.markAllAsTouched();
      return;
    }

    const value = this.returnForm.getRawValue();
    submitAssetChange(this.inventory.return(value.unitId, new ReturnAssetCustodyCommand({ returnCondition: value.returnCondition || undefined, needsRepair: value.needsRepair })), {
      saving: this.saving,
      toast: this.toast,
      success: $localize`:@@inventory.returned:The asset is returned.`,
      done: () => {
        this.returnForm.reset({ unitId: '', returnCondition: '', needsRepair: false });
        this.changed.emit();
      },
    });
  }

  writeOff(): void {
    if (this.writeOffForm.invalid) {
      this.writeOffForm.markAllAsTouched();
      return;
    }

    const value = this.writeOffForm.getRawValue();
    submitAssetChange(this.inventory.writeOffIssued(value.unitId, new WriteOffIssuedInventoryUnitCommand({ unitId: value.unitId, reason: value.reason })), {
      saving: this.saving,
      toast: this.toast,
      success: $localize`:@@inventory.writtenOff:The asset is written off and the holder is cleared.`,
      done: () => {
        this.writeOffForm.reset({ unitId: '', reason: '' });
        this.changed.emit();
      },
    });
  }
}
