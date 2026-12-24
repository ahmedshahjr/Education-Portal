import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { RouterLink } from '@angular/router';
import { problemMessages } from '../../core/http/problem-details';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { LeaveApplicationDto, LeaveClient, LeaveStatus, LeaveType, MyStaffAttendanceDayDto, StaffAttendanceClient, StaffAttendanceStatus } from '../../web-api-client';

/** Days of attendance the teacher sees on the Self-Service card. */
const ATTENDANCE_DAYS = 30;

/**
 * The teacher's own attendance days and leave history (EDP-18, Self-Service). The server reads the signed-in person from the
 * account, so the lists hold only this teacher's rows.
 */
@Component({
  selector: 'app-my-self-service',
  imports: [CalendarDatePipe, LoadingStateComponent, MatButtonModule, MatCardModule, RouterLink],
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

  /** The attendance state of one day, with the labels the staff attendance register uses. */
  protected attendanceLabel(status: StaffAttendanceStatus): string {
    switch (status) {
      case StaffAttendanceStatus.Present:
        return $localize`:@@staffAttendance.status.present:Present`;
      case StaffAttendanceStatus.Absent:
        return $localize`:@@staffAttendance.status.absent:Absent`;
      case StaffAttendanceStatus.Late:
        return $localize`:@@staffAttendance.status.late:Late`;
      case StaffAttendanceStatus.HalfDay:
        return $localize`:@@staffAttendance.status.halfDay:Half day`;
      case StaffAttendanceStatus.OnLeave:
        return $localize`:@@staffAttendance.status.onLeave:On leave`;
    }
  }

  /** The leave type's name, with the same translations as the HR leave page. */
  protected typeLabel(type: LeaveType): string {
    switch (type) {
      case LeaveType.Annual:
        return $localize`:@@staffLeave.type.annual:Annual`;
      case LeaveType.Sick:
        return $localize`:@@staffLeave.type.sick:Sick`;
      case LeaveType.Casual:
        return $localize`:@@staffLeave.type.casual:Casual`;
      case LeaveType.Parental:
        return $localize`:@@staffLeave.type.parental:Parental`;
      case LeaveType.Unpaid:
        return $localize`:@@staffLeave.type.unpaid:Unpaid`;
    }
  }

  /** The leave application's state, with the same translations as the HR leave page. */
  protected leaveStatusLabel(status: LeaveStatus): string {
    switch (status) {
      case LeaveStatus.Pending:
        return $localize`:@@staffLeave.status.pending:Pending`;
      case LeaveStatus.Approved:
        return $localize`:@@staffLeave.status.approved:Approved`;
      case LeaveStatus.Rejected:
        return $localize`:@@staffLeave.status.rejected:Rejected`;
      case LeaveStatus.Cancelled:
        return $localize`:@@staffLeave.status.cancelled:Cancelled`;
    }
  }
}
