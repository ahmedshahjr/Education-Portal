import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import { HouseholdsClient, UnlinkStudentFromHouseholdCommand } from '../../web-api-client';
import { HOUSEHOLD_REASON_MAX_LENGTH, householdReasonControl } from './household-link-reason';

/** The student who leaves the household. */
export interface RemoveHouseholdStudentData {
  readonly householdId: string;
  readonly studentId: string;
  readonly studentName: string;
}

/** Takes a student out of a household with a reason (EDP-31). The record stays in the audit trail. */
@Component({
  selector: 'app-remove-household-student-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatInputModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './remove-household-student.dialog.html',
})
export class RemoveHouseholdStudentDialog {
  protected readonly data = inject<RemoveHouseholdStudentData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<RemoveHouseholdStudentDialog, boolean>>(MatDialogRef);
  private readonly client = inject(HouseholdsClient);
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly reasonMax = HOUSEHOLD_REASON_MAX_LENGTH;
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly form = inject(FormBuilder).nonNullable.group({ reason: householdReasonControl() });

  protected save(): void {
    if (this.busy() || !readyToSave(this.form, this.host)) {
      return;
    }
    this.busy.set(true);
    this.errors.set([]);
    const { householdId, studentId } = this.data;
    const reason = this.form.getRawValue().reason.trim();
    this.client.unlinkStudentFromHousehold(householdId, studentId, new UnlinkStudentFromHouseholdCommand({ householdId, studentId, reason })).subscribe({
      next: () => {
        this.toast.success($localize`:@@households.studentRemoved:Student removed from the household.`);
        this.dialogRef.close(true);
      },
      error: (problem: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(problem));
      },
    });
  }
}
