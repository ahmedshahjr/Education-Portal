import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { RouterLink } from '@angular/router';
import { problemMessages } from '../../core/http/problem-details';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { fromPickerDate, toPickerDate } from '../../shared/date/picker-date';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { LeaveApplicationDto, LeaveClient, LeaveStatus, LeaveType, MyStaffAttendanceDayDto, StaffAttendanceClient, StaffAttendanceStatus, SubmitMyLeaveCommand } from '../../web-api-client';
import { leaveStatusLabel, leaveTypeLabel, staffAttendanceLabel } from '../../shared/labels/hr-labels';

/** Days of attendance the teacher sees on the Self-Service card. */
const ATTENDANCE_DAYS = 30;

/** The longest reason the server accepts for a leave request (LeaveApplication.ReasonMaxLength). */
const REASON_MAX_LENGTH = 500;

/** The leave types a teacher can ask for, in the order the HR office lists them. */
const REQUEST_TYPES: readonly LeaveType[] = [LeaveType.Annual, LeaveType.Sick, LeaveType.Casual, LeaveType.Parental, LeaveType.Unpaid];

/**
 * The teacher's own attendance days and leave history (EDP-18, Self-Service). The server reads the signed-in person from the
 * account, so the lists hold only this teacher's rows.
 */
@Component({
  selector: 'app-my-self-service',
  imports: [MatTableModule, CalendarDatePipe, LoadingStateComponent, MatButtonModule, MatCardModule, MatDatepickerModule, MatFormFieldModule, MatInputModule, MatSelectModule, RouterLink],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './my-self-service.component.html',
  styleUrl: './my-self-service.component.css',
})
export class MySelfServiceComponent implements OnInit {
  private readonly attendanceClient = inject(StaffAttendanceClient);
  private readonly leaveClient = inject(LeaveClient);

  protected readonly attendance = signal<readonly MyStaffAttendanceDayDto[] | null>(null);
  protected readonly attendanceError = signal<string | null>(null);
  protected readonly leave = signal<readonly LeaveApplicationDto[] | null>(null);
  protected readonly leaveError = signal<string | null>(null);

  protected readonly requestTypes = REQUEST_TYPES;
  protected readonly toPickerDate = toPickerDate;
  protected readonly fromPickerDate = fromPickerDate;
  protected readonly requestType = signal<LeaveType>(LeaveType.Annual);
  protected readonly requestStart = signal('');
  protected readonly requestEnd = signal('');
  protected readonly requestReason = signal('');
  protected readonly requestError = signal<string | null>(null);
  protected readonly requestBusy = signal(false);
  protected readonly requestSent = signal(false);

  ngOnInit(): void {
    this.loadAttendance();
    this.loadLeave();
  }

  protected loadAttendance(): void {
    this.attendanceError.set(null);
    this.attendance.set(null);
    // UTC midnight of today's local date, so the server reads the same calendar day the teacher sees.
    const now = new Date();
    const to = new Date(Date.UTC(now.getFullYear(), now.getMonth(), now.getDate()));
    const from = new Date(to);
    from.setUTCDate(to.getUTCDate() - ATTENDANCE_DAYS);
    this.attendanceClient.getMyStaffAttendance(from, to).subscribe({
      next: (rows) => this.attendance.set(rows),
      error: (error: unknown) => this.attendanceError.set(problemMessages(error)[0]),
    });
  }

  protected loadLeave(): void {
    this.leaveError.set(null);
    this.leave.set(null);
    this.leaveClient.getMyApplications().subscribe({
      next: (rows) => this.leave.set(rows),
      error: (error: unknown) => this.leaveError.set(problemMessages(error)[0]),
    });
  }

  /** Sends the teacher's own leave request. The checks mirror the server's rules, so a bad value is shown before any request. */
  protected submitRequest(): void {
    const error = this.requestValidationError();
    this.requestError.set(error);
    this.requestSent.set(false);
    if (error) {
      return;
    }

    this.requestBusy.set(true);
    // UTC midnight of the chosen calendar day, so the server reads the same date the teacher picked.
    const command = new SubmitMyLeaveCommand({
      type: this.requestType(),
      startDate: new Date(`${this.requestStart()}T00:00:00Z`),
      endDate: new Date(`${this.requestEnd()}T00:00:00Z`),
      reason: this.requestReason().trim(),
    });
    this.leaveClient.submitMyLeave(command).subscribe({
      next: () => {
        this.requestBusy.set(false);
        this.requestSent.set(true);
        this.requestStart.set('');
        this.requestEnd.set('');
        this.requestReason.set('');
        this.loadLeave();
      },
      error: (failure: unknown) => {
        this.requestBusy.set(false);
        this.requestError.set(problemMessages(failure)[0]);
      },
    });
  }

  /** The first problem with the request form, or null when it can be sent. */
  protected requestValidationError(): string | null {
    const reason = this.requestReason().trim();
    if (!this.requestStart() || !this.requestEnd() || reason.length === 0) {
      return $localize`:@@mySelfService.request.errorRequired:Choose the first and last day of leave and give a reason.`;
    }

    if (this.requestEnd() < this.requestStart()) {
      return $localize`:@@mySelfService.request.errorOrder:The last day cannot be before the first day.`;
    }

    if (reason.length > REASON_MAX_LENGTH) {
      return $localize`:@@mySelfService.request.errorReason:The reason is at most 500 characters.`;
    }

    return null;
  }

  /** The attendance state of one day, with the labels the staff attendance register uses. */
  protected attendanceLabel(status: StaffAttendanceStatus): string {
    return staffAttendanceLabel(status);
  }

  /** The leave type's name, with the same translations as the HR leave page. */
  protected typeLabel(type: LeaveType): string {
    return leaveTypeLabel(type);
  }

  /** The leave application's state, with the same translations as the HR leave page. */
  protected leaveStatusLabel(status: LeaveStatus): string {
    return leaveStatusLabel(status);
  }
}
