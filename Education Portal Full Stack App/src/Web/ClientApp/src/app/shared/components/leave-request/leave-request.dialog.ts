import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { Observable } from 'rxjs';
import { problemMessages } from '../../../core/http/problem-details';
import { LeaveType } from '../../../web-api-client';
import { pickerControl, pickerErrorState } from '../../date/picker-date';
import { leaveTypeLabel } from '../../labels/hr-labels';
import { readyToSave } from '../entity-form/form-checks';
import { FormDialogComponent } from '../entity-form/form-dialog.component';

/** The longest reason the server accepts (LeaveApplication.ReasonMaxLength, StudentLeaveRequest.ReasonMaxLength). */
const REASON_MAX_LENGTH = 500;

/** What was asked for. The days are `yyyy-MM-dd`; `type` is null when the request has no type. */
export interface LeaveRequest {
  readonly type: LeaveType | null;
  readonly startDate: string;
  readonly endDate: string;
  readonly reason: string;
}

export interface LeaveRequestData {
  /** Who the leave is for, shown under the heading. */
  readonly subject?: string;
  /** The leave types to choose from; empty for a student, whose leave has no type. */
  readonly types: readonly LeaveType[];
  readonly send: (request: LeaveRequest) => Observable<unknown>;
}

/** The last day must not be before the first day, as on the server. Both are `yyyy-MM-dd`, so they compare as text. */
function onOrAfterStart(end: AbstractControl): ValidationErrors | null {
  const start = end.parent?.get('startDate')?.value as string | undefined;
  return start && end.value && end.value < start ? { endsBeforeStart: true } : null;
}

/** Asks for leave: a teacher for themselves (EDP-18), or a parent for their child (EDP-65). Closes with true once it is sent. */
@Component({
  selector: 'app-leave-request-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatDatepickerModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './leave-request.dialog.html',
})
export class LeaveRequestDialog {
  protected readonly data = inject<LeaveRequestData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<LeaveRequestDialog, boolean>>(MatDialogRef);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly hint = this.data.subject ?? $localize`:@@form.requiredHint:Fields marked * are required.`;
  protected readonly typeLabel = leaveTypeLabel;
  protected readonly maxLength = REASON_MAX_LENGTH;
  protected readonly pickerControl = pickerControl;
  protected readonly pickerErrorState = pickerErrorState;
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly form = inject(FormBuilder).nonNullable.group({
    type: [this.data.types[0] ?? null],
    startDate: ['', Validators.required],
    endDate: ['', [Validators.required, onOrAfterStart]],
    reason: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(REASON_MAX_LENGTH)]],
  });

  constructor() {
    const { startDate, endDate } = this.form.controls;
    startDate.valueChanges.pipe(takeUntilDestroyed()).subscribe(() => endDate.updateValueAndValidity());
  }

  protected save(): void {
    if (this.busy() || !readyToSave(this.form, this.host)) {
      return;
    }
    const value = this.form.getRawValue();
    this.busy.set(true);
    this.errors.set([]);
    this.data.send({ ...value, reason: value.reason.trim() }).subscribe({
      next: () => this.dialogRef.close(true),
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
