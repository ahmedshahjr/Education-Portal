import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { SetStaffShiftHoursCommand, ShiftRoster, StaffAttendanceClient, StaffShiftHoursDto } from '../../web-api-client';
import { toApiTime } from '../academic-calendar/academic-calendar.logic';
import { shiftLabel } from './staff-attendance.logic';

/** The campus, and the hours it has now. */
export interface StaffShiftHoursData {
  readonly campusId: string;
  readonly hours: readonly StaffShiftHoursDto[];
}

/** The end cannot equal the start (the server's rule, mirrored). A night shift may end before it starts. */
function notAtStart(end: AbstractControl): ValidationErrors | null {
  return end.value && end.value === end.parent?.get('start')?.value ? { sameTime: true } : null;
}

/** Sets when a shift starts and ends on a campus (EDP-56). */
@Component({
  selector: 'app-staff-shift-hours-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './staff-shift-hours.dialog.html',
})
export class StaffShiftHoursDialog {
  private readonly data = inject<StaffShiftHoursData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<StaffShiftHoursDialog, boolean>>(MatDialogRef);
  private readonly attendance = inject(StaffAttendanceClient);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly shifts: readonly ShiftRoster[] = Object.values(ShiftRoster);
  protected readonly shiftLabel = shiftLabel;
  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly form = inject(FormBuilder).nonNullable.group({
    shift: [ShiftRoster.Morning as ShiftRoster, [Validators.required]],
    start: ['08:00', [Validators.required]],
    end: ['13:00', [Validators.required, notAtStart]],
  });

  constructor() {
    const { start, end } = this.form.controls;
    start.valueChanges.pipe(takeUntilDestroyed()).subscribe(() => end.updateValueAndValidity());
    this.showHours(ShiftRoster.Morning);
  }

  /** Fills in the hours the chosen shift has now; a shift without hours keeps what is typed. */
  protected showHours(shift: ShiftRoster): void {
    const hours = this.data.hours.find((entry) => entry.shift === shift);
    if (hours) {
      this.form.patchValue({ start: hours.startTime.slice(0, 5), end: hours.endTime.slice(0, 5) });
    }
  }

  protected save(): void {
    if (this.saving() || !readyToSave(this.form, this.host)) {
      return;
    }
    const { shift, start, end } = this.form.getRawValue();
    this.saving.set(true);
    this.errors.set([]);
    this.attendance
      .setShiftHours(undefined, new SetStaffShiftHoursCommand({ campusId: this.data.campusId, shift, startTime: toApiTime(start)!, endTime: toApiTime(end)! }))
      .subscribe({
        next: () => this.dialogRef.close(true),
        error: (error: unknown) => {
          this.saving.set(false);
          this.errors.set(problemMessages(error));
        },
      });
  }
}
