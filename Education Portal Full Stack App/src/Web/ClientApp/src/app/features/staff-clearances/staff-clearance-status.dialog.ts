import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidatorFn, Validators } from '@angular/forms';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { pickerControl, pickerErrorState } from '../../shared/date/picker-date';
import { ToastService } from '../../shared/services/toast.service';
import { ClearanceStatus, StaffClearanceDto, StaffClearancesClient, UpdateStaffClearanceStatusCommand } from '../../web-api-client';
import { clearanceStatusLabel, clearanceTypeLabel } from '../staff/staff.logic';

/** Statuses a user can set. Verifying also needs the Approve right, so the dialog leaves it out for others. */
const STATUS_CHOICES: readonly ClearanceStatus[] = [ClearanceStatus.Pending, ClearanceStatus.Verified, ClearanceStatus.Failed];

/** The day a date-only value falls on, as yyyy-mm-dd, in UTC (the same day the server compares with). */
const dayKey = (date: Date): string => date.toISOString().slice(0, 10);

/** A verified clearance needs an expiry date after today: the same rule the server applies (the picker shows this error). */
const expiryRequiredValidator: ValidatorFn = (control: AbstractControl) => {
  const status = control.parent?.get('status')?.value;
  const expiry = control.value as string;
  return status === ClearanceStatus.Verified && (!expiry || expiry <= dayKey(new Date())) ? { expiryRequired: true } : null;
};

/** The clearance to update, the status the dialog starts with, and whether the user may verify. */
export interface StaffClearanceStatusData {
  readonly clearance: StaffClearanceDto;
  readonly staffName: string;
  readonly status: ClearanceStatus;
  readonly canVerify: boolean;
}

/** Sets the status and the expiry date of a recorded clearance (EDP-53). The server checks the rights and the date again. */
@Component({
  selector: 'app-staff-clearance-status-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatDatepickerModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './staff-clearance-status.dialog.html',
})
export class StaffClearanceStatusDialog {
  private readonly data = inject<StaffClearanceStatusData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<StaffClearanceStatusDialog, boolean>>(MatDialogRef);
  private readonly clearances = inject(StaffClearancesClient);
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly subject = `${this.data.staffName} · ${clearanceTypeLabel(this.data.clearance.type)}`;
  protected readonly statuses = this.data.canVerify ? STATUS_CHOICES : STATUS_CHOICES.filter((status) => status !== ClearanceStatus.Verified);
  protected readonly statusLabel = clearanceStatusLabel;
  protected readonly pickerControl = pickerControl;
  protected readonly pickerErrorState = pickerErrorState;
  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly form = inject(FormBuilder).nonNullable.group({
    status: [this.data.status, [Validators.required]],
    expiry: [this.data.clearance.expiryDate ? dayKey(this.data.clearance.expiryDate) : '', [expiryRequiredValidator]],
  });

  constructor() {
    const { status, expiry } = this.form.controls;
    status.valueChanges.pipe(takeUntilDestroyed()).subscribe(() => expiry.updateValueAndValidity());
    expiry.updateValueAndValidity();
  }

  protected save(): void {
    if (this.saving() || !readyToSave(this.form, this.host)) {
      return;
    }
    const { status, expiry } = this.form.getRawValue();
    this.saving.set(true);
    this.errors.set([]);
    this.clearances
      .updateStatus(this.data.clearance.id, undefined, new UpdateStaffClearanceStatusCommand({ status, expiryDate: expiry ? new Date(expiry) : undefined }))
      .subscribe({
        next: () => {
          this.toast.success($localize`:@@staffClearances.updated:Clearance updated.`);
          this.dialogRef.close(true);
        },
        error: (error: unknown) => {
          this.saving.set(false);
          this.errors.set(problemMessages(error));
        },
      });
  }
}
