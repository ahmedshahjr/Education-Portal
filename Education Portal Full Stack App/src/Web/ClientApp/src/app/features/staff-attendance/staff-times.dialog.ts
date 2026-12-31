import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { formatCalendarDate } from '../../core/i18n/calendar-date.pipe';
import { LocaleService } from '../../core/i18n/locale.service';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { toPickerDate } from '../../shared/date/picker-date';
import { RecordStaffTimesCommand, StaffAttendanceClient, UserDetailsDto } from '../../web-api-client';
import { toApiTime } from '../academic-calendar/academic-calendar.logic';

/** The campus, the day (yyyy-MM-dd) and the people to choose from. */
export interface StaffTimesData {
  readonly campusId: string;
  readonly date: string;
  readonly staff: readonly UserDetailsDto[];
}

/** A check-out cannot be before the check-in (the server's rule, mirrored). */
function notBeforeCheckIn(checkOut: AbstractControl): ValidationErrors | null {
  const checkIn = checkOut.parent?.get('checkIn')?.value as string | undefined;
  return checkIn && checkOut.value && checkOut.value < checkIn ? { beforeCheckIn: true } : null;
}

/** Records when a staff member came and left on a day (EDP-56). One of the two times is enough. */
@Component({
  selector: 'app-staff-times-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './staff-times.dialog.html',
})
export class StaffTimesDialog {
  protected readonly data = inject<StaffTimesData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<StaffTimesDialog, boolean>>(MatDialogRef);
  private readonly attendance = inject(StaffAttendanceClient);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly day = formatCalendarDate(toPickerDate(this.data.date), inject(LocaleService).culture);
  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly form = inject(FormBuilder).nonNullable.group({
    staffId: ['', [Validators.required]],
    checkIn: [''],
    checkOut: ['', [notBeforeCheckIn]],
  });

  constructor() {
    const { checkIn, checkOut } = this.form.controls;
    checkIn.valueChanges.pipe(takeUntilDestroyed()).subscribe(() => checkOut.updateValueAndValidity());
  }

  protected save(): void {
    if (this.saving() || !readyToSave(this.form, this.host)) {
      return;
    }
    const { staffId, checkIn, checkOut } = this.form.getRawValue();
    if (!checkIn && !checkOut) {
      this.errors.set([$localize`:@@staffAttendance.times.none:Enter a check-in or a check-out time.`]);
      return;
    }
    this.saving.set(true);
    this.errors.set([]);
    this.attendance
      .recordTimes(undefined, new RecordStaffTimesCommand({
        staffId,
        campusId: this.data.campusId,
        date: new Date(this.data.date),
        checkInTime: toApiTime(checkIn),
        checkOutTime: toApiTime(checkOut),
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
