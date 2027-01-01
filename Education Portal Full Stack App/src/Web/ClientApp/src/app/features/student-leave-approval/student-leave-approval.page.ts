import { finalize } from 'rxjs';
import { ChangeDetectionStrategy, Component, computed, inject, signal, TemplateRef, viewChild } from '@angular/core';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { RightsService } from '../../core/rights/rights.service';
import { problemMessages } from '../../core/http/problem-details';
import { DataTableCellContext, DataTableColumn, DataTableComponent, DataTableFilters } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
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

/**
 * Student leave requests of the school's parents (EDP-65): a list that opens on the pending ones, and approve or reject buttons for pending
 * requests (Approve right on Parent communication). The server decides what the user may do and enforces the campus; the page
 * only follows the user's rights and mirrors the server's length limit so a wrong value is shown before a request is sent.
 */
@Component({
  selector: 'app-student-leave-approval-page',
  imports: [DataTableComponent, EmptyStateComponent, CalendarDatePipe, ReactiveFormsModule, MatButtonModule, MatCardModule, MatFormFieldModule, MatInputModule],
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
  protected readonly requests = signal<readonly StudentLeaveRequestDto[]>([]);
  protected readonly names = signal<ReadonlyMap<string, string>>(new Map());
  protected readonly busy = signal(false);
  protected readonly loading = signal(false);
  protected readonly loadError = signal<string | null>(null);
  protected readonly canDecide = computed(() => this.rights.can(ModuleCode.ParentCommunication, AccessRight.Approve));

  /** The list opens on the requests that wait for a decision. */
  protected readonly columnFilters = signal<DataTableFilters>({ status: [this.statusLabel(LeaveStatus.Pending)] });
  protected readonly remarks = new FormControl('', { nonNullable: true, validators: [Validators.maxLength(TEXT_MAX_LENGTH)] });

  private readonly datesCell = viewChild.required<TemplateRef<DataTableCellContext<StudentLeaveRequestDto>>>('datesCell');
  private readonly decideCell = viewChild.required<TemplateRef<DataTableCellContext<StudentLeaveRequestDto>>>('decideCell');

  protected readonly columns = computed<DataTableColumn<StudentLeaveRequestDto>[]>(() => [
    { key: 'student', header: $localize`:@@studentLeave.col.student:Student`, valueFn: (r) => this.studentName(r.studentId) },
    { key: 'dates', header: $localize`:@@studentLeave.col.dates:Dates`, valueFn: (r) => r.startDate.toISOString(), cell: this.datesCell() },
    { key: 'reason', header: $localize`:@@studentLeave.col.reason:Reason`, valueFn: (r) => r.reason },
    { key: 'status', filter: true, header: $localize`:@@studentLeave.col.status:Status`, valueFn: (r) => this.statusLabel(r.status) },
    { key: 'remarks', header: $localize`:@@studentLeave.col.remarks:Remarks`, valueFn: (r) => r.decisionRemarks ?? '' },
    ...(this.canDecide() ? [{ key: 'decide', header: $localize`:@@studentLeave.col.decide:Decision`, sortable: false, cell: this.decideCell() }] : []),
  ]);

  constructor() {
    this.people.getUserDetails(undefined).subscribe({
      next: (list) => this.names.set(new Map(list.map((p) => [p.id, `${p.firstName} ${p.lastName}`]))),
      error: (error: unknown) => this.toast.error(error),
    });
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.loadError.set(null);
    this.leave.getStudentLeaveRequests(undefined).subscribe({
      next: (rows) => {
        this.requests.set(rows);
        this.loading.set(false);
      },
      error: (error: unknown) => {
        this.loading.set(false);
        this.loadError.set(problemMessages(error)[0]);
        this.toast.error(error);
      },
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
