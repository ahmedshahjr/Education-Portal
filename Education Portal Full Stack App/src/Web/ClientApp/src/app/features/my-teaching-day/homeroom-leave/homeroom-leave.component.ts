import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { problemMessages } from '../../../core/http/problem-details';
import { CalendarDatePipe } from '../../../core/i18n/calendar-date.pipe';
import { ToastService } from '../../../shared/services/toast.service';
import { fromApiDate } from '../../academic-calendar/academic-calendar.logic';
import { DecideHomeroomLeaveCommand, LeaveStatus, StudentLeaveRequestDto, StudentLeaveRequestsClient } from '../../../web-api-client';

/**
 * Leave requests of the students on the rosters of the teacher's homeroom sections (EDP-63). The teacher approves or rejects a
 * pending request here; the server refuses any student outside their roster.
 */
@Component({
  selector: 'app-homeroom-leave',
  imports: [MatButtonModule, MatCardModule, MatFormFieldModule, MatInputModule, CalendarDatePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './homeroom-leave.component.html',
  styleUrl: './homeroom-leave.component.css',
})
export class HomeroomLeaveComponent {
  private readonly client = inject(StudentLeaveRequestsClient);
  private readonly toast = inject(ToastService);

  protected readonly pending = LeaveStatus.Pending;
  protected readonly rows = signal<readonly StudentLeaveRequestDto[]>([]);
  protected readonly loadError = signal<string | null>(null);
  protected readonly busyId = signal<string | null>(null);

  constructor() {
    this.load();
  }

  /** A date-only value from the API, as a local date for the calendarDate pipe. */
  protected day(value: Date): Date {
    return fromApiDate(value);
  }

  protected statusLabel(status: LeaveStatus): string {
    switch (status) {
      case LeaveStatus.Pending:
        return $localize`:@@homeroomLeave.pending:Pending`;
      case LeaveStatus.Approved:
        return $localize`:@@homeroomLeave.approved:Approved`;
      case LeaveStatus.Rejected:
        return $localize`:@@homeroomLeave.rejected:Rejected`;
      default:
        return '';
    }
  }

  protected load(): void {
    this.loadError.set(null);
    this.client.getHomeroomLeaveRequests().subscribe({
      next: (list) => this.rows.set(list),
      error: (err) => this.loadError.set(problemMessages(err)[0] ?? ''),
    });
  }

  protected decide(row: StudentLeaveRequestDto, approve: boolean, remarks: string): void {
    this.busyId.set(row.id);
    this.client.decideHomeroomLeaveRequest(row.id, new DecideHomeroomLeaveCommand({ leaveId: row.id, approve, remarks: remarks.trim() || undefined })).subscribe({
      next: () => {
        this.busyId.set(null);
        this.toast.success(
          approve
            ? $localize`:@@homeroomLeave.approvedToast:Leave approved.`
            : $localize`:@@homeroomLeave.rejectedToast:Leave rejected.`,
        );
        this.load();
      },
      error: (err) => {
        this.busyId.set(null);
        this.toast.error(err);
      },
    });
  }
}
