import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import { InventoryClient, InventoryUnitDto, ReturnAssetCustodyCommand } from '../../web-api-client';
import { CONDITION_MAX_LENGTH } from './inventory.logic';

/** Takes an asset back from its holder, with the inspection result and whether it needs a repair (EDP-68). */
@Component({
  selector: 'app-take-back-asset-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatCheckboxModule, MatFormFieldModule, MatInputModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './take-back-asset.dialog.html',
})
export class TakeBackAssetDialog {
  protected readonly unit = inject<InventoryUnitDto>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<TakeBackAssetDialog, boolean>>(MatDialogRef);
  private readonly inventory = inject(InventoryClient);
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly maxCondition = CONDITION_MAX_LENGTH;
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly form = inject(FormBuilder).nonNullable.group({
    returnCondition: ['', Validators.maxLength(CONDITION_MAX_LENGTH)],
    needsRepair: [false],
  });

  protected save(): void {
    if (this.busy() || !readyToSave(this.form, this.host)) {
      return;
    }
    const { returnCondition, needsRepair } = this.form.getRawValue();
    const request = this.inventory.return(this.unit.id, new ReturnAssetCustodyCommand({ returnCondition: returnCondition.trim() || undefined, needsRepair }));
    this.busy.set(true);
    this.errors.set([]);
    request.subscribe({
      next: () => {
        this.toast.success($localize`:@@inventory.returned:The asset is returned.`);
        this.dialogRef.close(true);
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
