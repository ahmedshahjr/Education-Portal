import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { MatTableModule } from '@angular/material/table';
import { LeaveBalanceDto } from '../../web-api-client';
import { leaveTypeLabel } from '../../shared/labels/hr-labels';

/** A person's leave balance by type: the allowance, the days used and the days left. */
@Component({
  selector: 'app-leave-balance-table',
  imports: [MatTableModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './leave-balance-table.component.html',
})
export class LeaveBalanceTableComponent {
  readonly balances = input.required<readonly LeaveBalanceDto[]>();
  /** The id of the caption; unique on the page that shows the table. */
  readonly captionId = input.required<string>();

  protected readonly columns = ['type', 'allowance', 'used', 'remaining'];
  protected readonly typeLabel = leaveTypeLabel;
}
