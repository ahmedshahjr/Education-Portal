import { DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { ChildFeesState } from './child-fees-state';
import { ChildInvoicesComponent } from './child-invoices.component';
import { ChildReceiptsComponent } from './child-receipts.component';

/** The selected child's balance, invoices and receipts (EDP-66). */
@Component({
  selector: 'app-child-fees',
  imports: [DecimalPipe, EmptyStateComponent, LoadingStateComponent, ChildInvoicesComponent, ChildReceiptsComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './child-fees.component.html',
  styleUrl: './my-children.page.css',
})
export class ChildFeesComponent {
  protected readonly state = inject(ChildFeesState);
}
