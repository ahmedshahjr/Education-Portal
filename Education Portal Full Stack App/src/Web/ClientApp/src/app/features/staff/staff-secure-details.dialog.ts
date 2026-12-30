import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import { SetStaffSecureDetailsCommand, StaffProfilesClient } from '../../web-api-client';
import { ibanValidator, regionalStaffIdValidator } from './staff.logic';

export interface StaffSecureDetailsData {
  readonly staffId: string;
}

/**
 * Saves the regional staff id and asks for a new bank account (EDP-52). The saved values are masked, so the fields start empty
 * and an empty field leaves its value unchanged. The server checks both again.
 */
@Component({
  selector: 'app-staff-secure-details-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatInputModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './staff-secure-details.dialog.html',
})
export class StaffSecureDetailsDialog {
  private readonly id = inject<StaffSecureDetailsData>(MAT_DIALOG_DATA).staffId;
  private readonly dialogRef = inject<MatDialogRef<StaffSecureDetailsDialog, boolean>>(MatDialogRef);
  private readonly staff = inject(StaffProfilesClient);
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly form = inject(FormBuilder).nonNullable.group({
    regionalStaffId: ['', regionalStaffIdValidator()],
    iban: ['', ibanValidator()],
  });

  protected save(): void {
    if (this.saving() || !readyToSave(this.form, this.host)) {
      return;
    }
    const { regionalStaffId, iban } = this.form.getRawValue();
    const newId = regionalStaffId.trim();
    const newIban = iban.trim();
    if (newId === '' && newIban === '') {
      this.errors.set([$localize`:@@staff.secureNothing:Enter a staff ID or a bank account.`]);
      return;
    }
    this.saving.set(true);
    this.errors.set([]);
    this.staff.setSecureDetails(this.id, new SetStaffSecureDetailsCommand({ id: this.id, regionalStaffId: newId || undefined, iban: newIban || undefined })).subscribe({
      next: () => {
        this.toast.success(newIban === '' ? $localize`:@@staff.staffIdSaved:Staff ID saved.` : $localize`:@@staff.ibanRequested:Bank account change sent for approval.`);
        this.dialogRef.close(true);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
