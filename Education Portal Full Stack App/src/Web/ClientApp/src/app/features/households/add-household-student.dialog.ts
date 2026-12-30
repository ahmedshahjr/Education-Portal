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
import { HouseholdsClient, LinkStudentToHouseholdCommand, StudentDirectoryItemDto } from '../../web-api-client';
import { HOUSEHOLD_REASON_MAX_LENGTH, householdReasonControl } from './household-link-reason';

/** The household, and the students who are not in it yet. */
export interface AddHouseholdStudentData {
  readonly householdId: string;
  readonly candidates: readonly StudentDirectoryItemDto[];
}

/** Places a student in a household with a reason (EDP-31). The server refuses a student already in another household. */
@Component({
  selector: 'app-add-household-student-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './add-household-student.dialog.html',
})
export class AddHouseholdStudentDialog {
  protected readonly data = inject<AddHouseholdStudentData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<AddHouseholdStudentDialog, boolean>>(MatDialogRef);
  private readonly client = inject(HouseholdsClient);
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly reasonMax = HOUSEHOLD_REASON_MAX_LENGTH;
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly form = inject(FormBuilder).nonNullable.group({
    studentId: ['', Validators.required],
    reason: householdReasonControl(),
  });

  protected save(): void {
    if (this.busy() || !readyToSave(this.form, this.host)) {
      return;
    }
    this.busy.set(true);
    this.errors.set([]);
    const { householdId } = this.data;
    const { studentId, reason } = this.form.getRawValue();
    this.client.placeStudentInHousehold(householdId, studentId, new LinkStudentToHouseholdCommand({ householdId, studentId, reason: reason.trim() })).subscribe({
      next: () => {
        this.toast.success($localize`:@@households.studentAdded:Student added to the household.`);
        this.dialogRef.close(true);
      },
      error: (problem: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(problem));
      },
    });
  }
}
