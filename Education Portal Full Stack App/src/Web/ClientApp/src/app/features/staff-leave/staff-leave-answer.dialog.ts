import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { leaveTypeLabel } from '../../shared/labels/hr-labels';
import { CancelLeaveCommand, DecideLeaveCommand, LeaveApplicationDto, LeaveClient } from '../../web-api-client';
import { LEAVE_TEXT_MAX_LENGTH } from './staff-leave.logic';

/** What happens to a leave: a pending one is approved or rejected, an approved one is cancelled. */
export type LeaveAnswer = 'approve' | 'reject' | 'cancel';

export interface StaffLeaveAnswerData {
  readonly leave: LeaveApplicationDto;
  readonly answer: LeaveAnswer;
}

const HEADINGS: Readonly<Record<LeaveAnswer, () => string>> = {
  approve: () => $localize`:@@staffLeave.approveTitle:Approve this leave`,
  reject: () => $localize`:@@staffLeave.rejectTitle:Reject this leave`,
  cancel: () => $localize`:@@staffLeave.cancelTitle:Cancel this leave`,
};

/** Decides or cancels a leave (EDP-57). Remarks on a decision are optional; a cancellation needs its reason. */
@Component({
  selector: 'app-staff-leave-answer-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatInputModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './staff-leave-answer.dialog.html',
})
export class StaffLeaveAnswerDialog {
  private readonly data = inject<StaffLeaveAnswerData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<StaffLeaveAnswerDialog, boolean>>(MatDialogRef);
  private readonly leave = inject(LeaveClient);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly heading = HEADINGS[this.data.answer]();
  protected readonly subject = `${this.data.leave.staffName} · ${leaveTypeLabel(this.data.leave.type)}`;
  protected readonly isCancel = this.data.answer === 'cancel';
  protected readonly maxLength = LEAVE_TEXT_MAX_LENGTH;
  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly form = inject(FormBuilder).nonNullable.group({
    text: ['', this.isCancel ? [Validators.required, Validators.pattern(/\S/), Validators.maxLength(LEAVE_TEXT_MAX_LENGTH)] : [Validators.maxLength(LEAVE_TEXT_MAX_LENGTH)]],
  });

  protected save(): void {
    if (this.saving() || !readyToSave(this.form, this.host)) {
      return;
    }
    const leaveId = this.data.leave.id;
    const text = this.form.controls.text.value.trim();
    this.saving.set(true);
    this.errors.set([]);
    const request = this.isCancel
      ? this.leave.cancelLeave(leaveId, undefined, new CancelLeaveCommand({ leaveId, reason: text }))
      : this.leave.decide2(leaveId, undefined, new DecideLeaveCommand({ leaveId, approve: this.data.answer === 'approve', remarks: text || undefined }));
    request.subscribe({
      next: () => this.dialogRef.close(true),
      error: (error: unknown) => {
        this.saving.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
