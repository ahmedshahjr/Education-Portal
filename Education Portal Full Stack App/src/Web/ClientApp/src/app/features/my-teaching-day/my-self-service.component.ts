import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { MatTableModule } from '@angular/material/table';
import { RouterLink } from '@angular/router';
import { problemMessages } from '../../core/http/problem-details';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { FORM_DIALOG } from '../../shared/components/entity-form/form-dialog.component';
import { LeaveRequestData, LeaveRequestDialog } from '../../shared/components/leave-request/leave-request.dialog';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { ToastService } from '../../shared/services/toast.service';
import { LeaveApplicationDto, LeaveClient, LeaveStatus, LeaveType, MyStaffAttendanceDayDto, StaffAttendanceClient, StaffAttendanceStatus, SubmitMyLeaveCommand } from '../../web-api-client';
import { leaveStatusLabel, leaveTypeLabel, staffAttendanceLabel } from '../../shared/labels/hr-labels';

/** Days of attendance the teacher sees on the Self-Service card. */
const ATTENDANCE_DAYS = 30;

/** The leave types a teacher can ask for, in the order the HR office lists them. */
const REQUEST_TYPES: readonly LeaveType[] = [LeaveType.Annual, LeaveType.Sick, LeaveType.Casual, LeaveType.Parental, LeaveType.Unpaid];

/**
 * The teacher's own attendance days and leave history (EDP-18, Self-Service). The server reads the signed-in person from the
 * account, so the lists hold only this teacher's rows.
 */
@Component({
  selector: 'app-my-self-service',
  imports: [MatTableModule, CalendarDatePipe, LoadingStateComponent, MatButtonModule, MatCardModule, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './my-self-service.component.html',
  styleUrl: './my-self-service.component.css',
})
export class MySelfServiceComponent implements OnInit {
  private readonly attendanceClient = inject(StaffAttendanceClient);
  private readonly leaveClient = inject(LeaveClient);
  private readonly dialog = inject(MatDialog);
  private readonly toast = inject(ToastService);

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

  /** Asks for the teacher's own leave, then lists it with the others. */
  protected requestLeave(): void {
    const data: LeaveRequestData = {
      types: REQUEST_TYPES,
      // UTC midnight of the chosen calendar day, so the server reads the same date the teacher picked.
      send: ({ type, startDate, endDate, reason }) =>
        this.leaveClient.submitMyLeave(
          new SubmitMyLeaveCommand({ type: type!, startDate: new Date(`${startDate}T00:00:00Z`), endDate: new Date(`${endDate}T00:00:00Z`), reason }),
        ),
    };
    this.dialog
      .open<LeaveRequestDialog, LeaveRequestData, boolean>(LeaveRequestDialog, { ...FORM_DIALOG, data })
      .afterClosed()
      .subscribe((sent) => {
        if (sent) {
          this.toast.success($localize`:@@mySelfService.request.sent:Your leave request was sent to the HR office.`);
          this.loadLeave();
        }
      });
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
