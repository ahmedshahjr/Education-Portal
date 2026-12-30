import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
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
import { leaveTypeLabel } from '../../shared/labels/hr-labels';
import { ApplyLeaveCommand, LeaveClient, LeaveType, UserDetailsDto } from '../../web-api-client';
import { LEAVE_TEXT_MAX_LENGTH, LEAVE_TYPES } from './staff-leave.logic';

/** The campus the leave belongs to, and the people to choose from. */
export interface StaffLeaveApplyData {
  readonly campusId: string;
  readonly staff: readonly UserDetailsDto[];
}

/** The last day must not be before the first day (the server's DateRangeInvalid). Both are `yyyy-mm-dd`, so they compare as text. */
function onOrAfterStart(end: AbstractControl): ValidationErrors | null {
  const start = end.parent?.get('startDate')?.value as string | undefined;
  return start && end.value && end.value < start ? { endsBeforeStart: true } : null;
}

/** Applies for leave for a staff member (EDP-57). The server counts the days and checks the dates again. */
@Component({
  selector: 'app-staff-leave-apply-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatDatepickerModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './staff-leave-apply.dialog.html',
})
export class StaffLeaveApplyDialog {
  protected readonly data = inject<StaffLeaveApplyData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<StaffLeaveApplyDialog, boolean>>(MatDialogRef);
  private readonly leave = inject(LeaveClient);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly types = LEAVE_TYPES;
  protected readonly typeLabel = leaveTypeLabel;
  protected readonly maxLength = LEAVE_TEXT_MAX_LENGTH;
  protected readonly pickerControl = pickerControl;
  protected readonly pickerErrorState = pickerErrorState;
  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly form = inject(FormBuilder).nonNullable.group({
    staffId: ['', [Validators.required]],
    type: [LeaveType.Annual, [Validators.required]],
    startDate: [new Date().toISOString().slice(0, 10), [Validators.required]],
    endDate: [new Date().toISOString().slice(0, 10), [Validators.required, onOrAfterStart]],
    reason: ['', [Validators.required, Validators.maxLength(LEAVE_TEXT_MAX_LENGTH)]],
  });

  constructor() {
    const { startDate, endDate } = this.form.controls;
    startDate.valueChanges.pipe(takeUntilDestroyed()).subscribe(() => endDate.updateValueAndValidity());
  }

  protected save(): void {
    if (this.saving() || !readyToSave(this.form, this.host)) {
      return;
    }
    const value = this.form.getRawValue();
    this.saving.set(true);
    this.errors.set([]);
    this.leave
      .apply(undefined, new ApplyLeaveCommand({
        staffId: value.staffId,
        campusId: this.data.campusId,
        type: value.type,
        startDate: new Date(value.startDate),
        endDate: new Date(value.endDate),
        reason: value.reason.trim(),
      }))
      .subscribe({
        next: () => this.dialogRef.close(true),
        error: (error: unknown) => {
          this.saving.set(false);
          this.errors.set(problemMessages(error));
        },
      });
  }
}
