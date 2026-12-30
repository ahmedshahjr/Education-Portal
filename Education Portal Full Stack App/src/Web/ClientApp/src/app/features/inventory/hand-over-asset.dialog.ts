import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import { InventoryClient, InventoryUnitDto, IssueAssetCustodyCommand, UserDetailsClient, UserDetailsDto } from '../../web-api-client';
import { CONDITION_MAX_LENGTH, requiredText } from './inventory.logic';

/** Hands an available asset to a staff member, with its condition at handover (EDP-68). */
@Component({
  selector: 'app-hand-over-asset-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './hand-over-asset.dialog.html',
})
export class HandOverAssetDialog {
  protected readonly unit = inject<InventoryUnitDto>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<HandOverAssetDialog, boolean>>(MatDialogRef);
  private readonly inventory = inject(InventoryClient);
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly maxCondition = CONDITION_MAX_LENGTH;
  /** The people an asset can be handed to. */
  protected readonly people = signal<readonly UserDetailsDto[]>([]);
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly form = inject(FormBuilder).nonNullable.group({
    holderId: ['', Validators.required],
    issueCondition: ['', requiredText(CONDITION_MAX_LENGTH)],
  });

  constructor() {
    inject(UserDetailsClient)
      .getUserDetails(undefined)
      .subscribe({
        next: (people) => this.people.set(people),
        error: (error: unknown) => this.errors.set(problemMessages(error)),
      });
  }

  protected save(): void {
    if (this.busy() || !readyToSave(this.form, this.host)) {
      return;
    }
    const { holderId, issueCondition } = this.form.getRawValue();
    const request = this.inventory.issue(this.unit.id, new IssueAssetCustodyCommand({ holderId, issueCondition: issueCondition.trim() }));
    this.busy.set(true);
    this.errors.set([]);
    request.subscribe({
      next: () => {
        this.toast.success($localize`:@@inventory.issued:The asset is handed over.`);
        this.dialogRef.close(true);
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
