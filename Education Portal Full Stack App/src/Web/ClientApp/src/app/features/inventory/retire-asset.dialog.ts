import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { Observable } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import { InventoryClient, InventoryStatus, InventoryUnitDto, RetireInventoryUnitCommand, WriteOffIssuedInventoryUnitCommand } from '../../web-api-client';
import { requiredText, RETIRE_REASON_MAX_LENGTH, WRITE_OFF_REASON_MAX_LENGTH } from './inventory.logic';

/** Takes an asset out of use for good, with the reason (EDP-68). Writing off one that is still held also closes the holder's custody. */
@Component({
  selector: 'app-retire-asset-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatInputModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './retire-asset.dialog.html',
})
export class RetireAssetDialog {
  protected readonly unit = inject<InventoryUnitDto>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<RetireAssetDialog, boolean>>(MatDialogRef);
  private readonly inventory = inject(InventoryClient);
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  private readonly held = this.unit.status === InventoryStatus.Issued;
  protected readonly texts = this.held
    ? {
        heading: $localize`:@@inventory.writeOffHeading:Write off an asset still held`,
        save: $localize`:@@inventory.writeOff:Write off`,
        done: $localize`:@@inventory.writtenOff:The asset is written off and the holder is cleared.`,
      }
    : {
        heading: $localize`:@@inventory.retireHeading:Retire an asset`,
        save: $localize`:@@inventory.retire:Retire`,
        done: $localize`:@@inventory.retired:The asset is retired.`,
      };
  protected readonly maxReason = this.held ? WRITE_OFF_REASON_MAX_LENGTH : RETIRE_REASON_MAX_LENGTH;
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly form = inject(FormBuilder).nonNullable.group({ reason: ['', requiredText(this.maxReason)] });

  protected save(): void {
    if (this.busy() || !readyToSave(this.form, this.host)) {
      return;
    }
    const values = { unitId: this.unit.id, reason: this.form.getRawValue().reason.trim() };
    const request: Observable<unknown> = this.held
      ? this.inventory.writeOffIssued(this.unit.id, new WriteOffIssuedInventoryUnitCommand(values))
      : this.inventory.retire(this.unit.id, new RetireInventoryUnitCommand(values));
    this.busy.set(true);
    this.errors.set([]);
    request.subscribe({
      next: () => {
        this.toast.success(this.texts.done);
        this.dialogRef.close(true);
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
