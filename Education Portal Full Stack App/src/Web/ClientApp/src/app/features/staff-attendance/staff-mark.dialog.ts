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
import { staffAttendanceLabel } from '../../shared/labels/hr-labels';
import { RecordStaffAttendanceCommand, StaffAttendanceClient, StaffAttendanceDto, StaffAttendanceStatus, UserDetailsDto } from '../../web-api-client';
import { fromApiDate } from '../academic-calendar/academic-calendar.logic';
import { ATTENDANCE_STATUSES } from './staff-attendance.logic';

/** The server's limit (StaffAttendance.RemarksMaxLength), mirrored. */
const REMARKS_MAX_LENGTH = 200;

/** The campus and day of the mark, the people to choose from, and the recorded mark when it is corrected. */
export interface StaffMarkData {
  readonly campusId: string;
  readonly date: Date;
  readonly staff: readonly UserDetailsDto[];
  readonly mark?: StaffAttendanceDto;
}

/**
 * Records one staff member's mark for a day, or corrects a recorded one (EDP-56). A changed status needs remarks saying why, as
 * the server requires. The people of a campus are marked together in the register on the page.
 */
@Component({
  selector: 'app-staff-mark-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './staff-mark.dialog.html',
})
export class StaffMarkDialog {
  protected readonly data = inject<StaffMarkData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<StaffMarkDialog, boolean>>(MatDialogRef);
  private readonly attendance = inject(StaffAttendanceClient);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly heading = this.data.mark
    ? $localize`:@@staffAttendance.correct.title:Correct a recorded mark`
    : $localize`:@@staffAttendance.form.record:Record attendance`;
  private readonly day = formatCalendarDate(fromApiDate(this.data.date), inject(LocaleService).culture);
  protected readonly subject = this.data.mark ? `${this.data.mark.staffName}, ${this.day}` : this.day;
  protected readonly statuses = ATTENDANCE_STATUSES;
  protected readonly statusLabel = staffAttendanceLabel;
  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly form = inject(FormBuilder).nonNullable.group({
    staffId: [this.data.mark?.staffId ?? '', [Validators.required]],
    status: [this.data.mark?.status ?? StaffAttendanceStatus.Present, [Validators.required]],
    remarks: [this.data.mark?.remarks ?? '', [Validators.maxLength(REMARKS_MAX_LENGTH), (control: AbstractControl) => this.reasonForChange(control)]],
  });

  constructor() {
    const { status, remarks } = this.form.controls;
    status.valueChanges.pipe(takeUntilDestroyed()).subscribe(() => remarks.updateValueAndValidity());
  }

  protected save(): void {
    if (this.saving() || !readyToSave(this.form, this.host)) {
      return;
    }
    const { staffId, status, remarks } = this.form.getRawValue();
    const { campusId, date } = this.data;
    this.saving.set(true);
    this.errors.set([]);
    this.attendance
      .recordAttendance(undefined, new RecordStaffAttendanceCommand({ staffId, campusId, date, status, remarks: remarks.trim() || undefined }))
      .subscribe({
        next: () => this.dialogRef.close(true),
        error: (error: unknown) => {
          this.saving.set(false);
          this.errors.set(problemMessages(error));
        },
      });
  }

  private reasonForChange(remarks: AbstractControl): ValidationErrors | null {
    const status = remarks.parent?.get('status')?.value as StaffAttendanceStatus | undefined;
    return this.data.mark && status !== this.data.mark.status && !remarks.value?.trim() ? { reasonNeeded: true } : null;
  }
}
