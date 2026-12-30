import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { LocalDatePipe } from '../../core/i18n/local-date.pipe';
import { ConfirmationService } from '../../shared/components/confirm-dialog/confirmation.service';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { FORM_DIALOG } from '../../shared/components/entity-form/form-dialog.component';
import { LeaveRequestData, LeaveRequestDialog } from '../../shared/components/leave-request/leave-request.dialog';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { toPickerDate } from '../../shared/date/picker-date';
import { ToastService } from '../../shared/services/toast.service';
import { ApplyStudentLeaveCommand, MyChildLeaveRequestDto, ParentsClient } from '../../web-api-client';
import { ChildRecords } from './child-records';
import { ChildSelection } from './child-selection';

/** Lists the selected child's leave requests, sends a new one and withdraws one the school has not decided (EDP-65). */
@Component({
  selector: 'app-child-leave',
  imports: [CalendarDatePipe, LocalDatePipe, MatButtonModule, EmptyStateComponent, LoadingStateComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './child-leave.component.html',
  styleUrl: './my-children.page.css',
})
export class ChildLeaveComponent {
  private readonly parents = inject(ParentsClient);
  private readonly selection = inject(ChildSelection);
  private readonly dialog = inject(MatDialog);
  private readonly confirmation = inject(ConfirmationService);
  private readonly toast = inject(ToastService);
  protected readonly records = inject(ChildRecords);

  /** Asks for leave for the selected child. The server checks the link and the module. */
  protected request(): void {
    const childId = this.selection.selectedId()!;
    const child = this.selection.children()?.find((item) => item.id === childId);
    const data: LeaveRequestData = {
      subject: child ? `${child.firstName} ${child.lastName}` : undefined,
      types: [],
      send: ({ startDate, endDate, reason }) =>
        this.parents.applyStudentLeave(
          new ApplyStudentLeaveCommand({ studentId: childId, startDate: toPickerDate(startDate)!, endDate: toPickerDate(endDate)!, reason }),
        ),
    };
    this.dialog
      .open<LeaveRequestDialog, LeaveRequestData, boolean>(LeaveRequestDialog, { ...FORM_DIALOG, data })
      .afterClosed()
      .subscribe((sent) => {
        if (sent) {
          this.toast.success($localize`:@@myChildren.leaveSent:The leave request was sent`);
          this.records.loadLeaves(childId);
        }
      });
  }

  /** Withdraws a pending request after a question; the server refuses a decided one. */
  protected cancel(row: MyChildLeaveRequestDto): void {
    const childId = this.selection.selectedId()!;
    this.confirmation
      .ask({
        kind: 'warning',
        title: $localize`:@@myChildren.leaveCancelTitle:Cancel this leave request?`,
        item: row.reason,
        message: $localize`:@@myChildren.leaveCancelMessage:The school will no longer see it as waiting. You can send a new request.`,
        confirmLabel: $localize`:@@myChildren.leaveCancel:Cancel request`,
        cancelLabel: $localize`:@@myChildren.leaveKeep:Keep request`,
      })
      .subscribe((confirmed) => {
        if (confirmed) {
          this.parents.cancelStudentLeave(row.id).subscribe({
            next: () => this.records.loadLeaves(childId),
            error: (error: unknown) => this.toast.error(error),
          });
        }
      });
  }

  protected leaveStatusLabel(status: string): string {
    switch (status) {
      case 'Approved':
        return $localize`:@@myChildren.leaveStatusApproved:Approved`;
      case 'Rejected':
        return $localize`:@@myChildren.leaveStatusRejected:Rejected`;
      case 'Cancelled':
        return $localize`:@@myChildren.leaveStatusCancelled:Cancelled`;
      default:
        return $localize`:@@myChildren.leaveStatusPending:Waiting for the school`;
    }
  }
}
