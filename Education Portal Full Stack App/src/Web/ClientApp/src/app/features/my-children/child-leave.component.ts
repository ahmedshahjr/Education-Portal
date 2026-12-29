import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { LocalDatePipe } from '../../core/i18n/local-date.pipe';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { pickerControl, pickerErrorState } from '../../shared/date/picker-date';
import { ChildLeaveState } from './child-leave-state';

/** Sends a leave request for the selected child and lists the requests made (EDP-65). */
@Component({
  selector: 'app-child-leave',
  imports: [CalendarDatePipe, LocalDatePipe, ReactiveFormsModule, MatButtonModule, MatDatepickerModule, MatFormFieldModule, MatInputModule, EmptyStateComponent, LoadingStateComponent],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './child-leave.component.html',
  styleUrl: './my-children.page.css',
})
export class ChildLeaveComponent {
  protected readonly state = inject(ChildLeaveState);
  protected readonly pickerControl = pickerControl;
  protected readonly pickerErrorState = pickerErrorState;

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
