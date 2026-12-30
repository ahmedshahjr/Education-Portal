import { inject, Injectable, signal } from '@angular/core';
import { AbstractControl, FormBuilder, FormGroupDirective, ValidationErrors, Validators } from '@angular/forms';
import { problemMessages } from '../../core/http/problem-details';
import { ApplyStudentLeaveCommand, MyChildLeaveRequestDto, ParentsClient } from '../../web-api-client';
import { ChildRecords } from './child-records';
import { ChildSelection } from './child-selection';

/** The leave request being written and sent, kept while the parent looks at other tabs (EDP-65). */
@Injectable()
export class ChildLeaveState {
  private readonly parents = inject(ParentsClient);
  private readonly selection = inject(ChildSelection);
  readonly records = inject(ChildRecords);

  readonly saveError = signal<string | null>(null);
  readonly sent = signal(false);
  readonly saving = signal(false);

  /** Client mirror of the server's rules for a leave request (EDP-65): both days, the last not before the first, a reason of at most 500 characters. */
  readonly form = inject(FormBuilder).nonNullable.group({
    startDate: ['', Validators.required],
    endDate: ['', [Validators.required, notBeforeStart]],
    reason: ['', [Validators.required, Validators.maxLength(500)]],
  });

  /** Forgets the previous child's request. */
  reset(): void {
    this.sent.set(false);
    this.saveError.set(null);
    this.form.reset();
  }

  /** Sends a leave request for the selected child, then lists the requests again. The server checks the link and the module. */
  send(formDirective: FormGroupDirective): void {
    const childId = this.selection.selectedId()!;
    if (this.form.invalid || this.saving()) {
      this.form.markAllAsTouched();
      return;
    }
    const value = this.form.getRawValue();
    this.saving.set(true);
    this.saveError.set(null);
    this.sent.set(false);
    this.parents
      .applyStudentLeave(
        new ApplyStudentLeaveCommand({
          studentId: childId,
          startDate: dayOf(value.startDate),
          endDate: dayOf(value.endDate),
          reason: value.reason,
        }),
      )
      .subscribe({
        next: () => {
          this.saving.set(false);
          // resetForm also clears "submitted", so the emptied fields are not shown as errors.
          formDirective.resetForm();
          this.sent.set(true);
          this.records.loadLeaves(childId);
        },
        error: (error: unknown) => {
          this.saving.set(false);
          this.saveError.set(problemMessages(error)[0]);
        },
      });
  }

  /** Only a pending request can be withdrawn; the server refuses a decided one (EDP-65). */
  canCancel(row: MyChildLeaveRequestDto): boolean {
    return row.status === 'Pending';
  }

  /** Withdraws a pending leave request of the selected child, then lists the requests again. */
  cancel(row: MyChildLeaveRequestDto): void {
    const childId = this.selection.selectedId()!;
    this.saveError.set(null);
    this.parents.cancelStudentLeave(row.id).subscribe({
      next: () => this.records.loadLeaves(childId),
      error: (error: unknown) => this.saveError.set(problemMessages(error)[0]),
    });
  }
}

/** A `yyyy-MM-dd` value from a date input, as local midnight: the generated client sends it back as the same calendar day. */
function dayOf(value: string): Date {
  const [year, month, day] = value.split('-').map(Number);
  return new Date(year, month - 1, day);
}

/** The last day must not be before the first day (the server rule ApplyStudentLeaveCommandValidator). */
function notBeforeStart(control: AbstractControl): ValidationErrors | null {
  const start = control.parent?.get('startDate')?.value;
  const end = control.value;
  return start && end && end < start ? { notBeforeStart: true } : null;
}
