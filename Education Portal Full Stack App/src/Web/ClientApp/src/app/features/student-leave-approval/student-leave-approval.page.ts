import { finalize } from 'rxjs';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { MatInputModule } from '@angular/material/input';
import { MatTableModule } from '@angular/material/table';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { RightsService } from '../../core/rights/rights.service';
import { ToastService } from '../../shared/services/toast.service';
import {
  AccessRight,
  DecideStudentLeaveCommand,
  LeaveStatus,
  ModuleCode,
  StudentLeaveRequestDto,
  StudentLeaveRequestsClient,
  UserDetailsClient,
} from '../../web-api-client';

/** The decision remarks are capped at 500 characters on the server (EDP-65). */
const TEXT_MAX_LENGTH = 500;

/** The filter values: `undefined` shows every status. */
type StatusFilter = LeaveStatus | undefined;

/**
 * Student leave requests of the school's parents (EDP-65): a list filtered by status, and approve or reject buttons for pending
 * requests (Approve right on Parent communication). The server decides what the user may do and enforces the campus; the page
 * only follows the user's rights and mirrors the server's length limit so a wrong value is shown before a request is sent.
 */
@Component({
  selector: 'app-student-leave-approval-page',
  imports: [MatTableModule, CalendarDatePipe, ReactiveFormsModule, MatButtonModule, MatCardModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  templateUrl: './student-leave-approval.page.html',
  styleUrl: './student-leave-approval.page.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StudentLeaveApprovalPage {
  private readonly leave = inject(StudentLeaveRequestsClient);
  private readonly people = inject(UserDetailsClient);
  private readonly rights = inject(RightsService);
  private readonly toast = inject(ToastService);

  protected readonly maxLength = TEXT_MAX_LENGTH;
  protected readonly statuses: readonly LeaveStatus[] = [LeaveStatus.Pending, LeaveStatus.Approved, LeaveStatus.Rejected];
  protected readonly requests = signal<readonly StudentLeaveRequestDto[]>([]);
  protected readonly names = signal<ReadonlyMap<string, string>>(new Map());
  protected readonly busy = signal(false);
  protected readonly canDecide = computed(() => this.rights.can(ModuleCode.ParentCommunication, AccessRight.Approve));

  protected readonly filter = new FormControl<StatusFilter>(LeaveStatus.Pending);
  protected readonly remarks = new FormControl('', { nonNullable: true, validators: [Validators.maxLength(TEXT_MAX_LENGTH)] });

  constructor() {
    this.people.getUserDetails(undefined).subscribe({
      next: (list) => this.names.set(new Map(list.map((p) => [p.id, `${p.firstName} ${p.lastName}`]))),
      error: (error: unknown) => this.toast.error(error),
    });
    this.filter.valueChanges.subscribe(() => this.load());
    this.load();
  }

  protected load(): void {
    this.leave.getStudentLeaveRequests(this.filter.value).subscribe({
      next: (rows) => this.requests.set(rows),
      error: (error: unknown) => this.toast.error(error),
    });
  }

  protected studentName(studentId: string): string {
    return this.names().get(studentId) ?? '';
  }

  protected statusLabel(status: LeaveStatus): string {
    switch (status) {
      case LeaveStatus.Pending:
        return $localize`:@@studentLeave.status.pending:Pending`;
      case LeaveStatus.Approved:
        return $localize`:@@studentLeave.status.approved:Approved`;
      case LeaveStatus.Rejected:
        return $localize`:@@studentLeave.status.rejected:Rejected`;
      case LeaveStatus.Cancelled:
        return $localize`:@@studentLeave.status.cancelled:Cancelled`;
    }
  }

  protected decide(row: StudentLeaveRequestDto, approve: boolean): void {
    if (this.remarks.invalid || this.busy()) {
      this.remarks.markAsTouched();
      return;
    }
    const remarks = this.remarks.value.trim();
    this.busy.set(true);
    this.leave
      .decideStudentLeaveRequest(row.id, new DecideStudentLeaveCommand({ leaveId: row.id, approve, remarks: remarks || undefined }))
      .pipe(finalize(() => this.busy.set(false)))
      .subscribe({
        next: () => {
          this.remarks.reset('');
          this.load();
        },
        error: (error: unknown) => this.toast.error(error),
      });
  }
}
