import { DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, input } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { MyChildFeesDto } from '../../web-api-client';
import { ChildFeesState } from './child-fees-state';
import { paymentMethodLabel, receiptStatusLabel } from './fee-labels';

/** The receipts, and one receipt opened read only (EDP-66). */
@Component({
  selector: 'app-child-receipts',
  imports: [CalendarDatePipe, DecimalPipe, MatButtonModule, EmptyStateComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './child-receipts.component.html',
  styleUrl: './my-children.page.css',
})
export class ChildReceiptsComponent {
  readonly data = input.required<MyChildFeesDto>();
  protected readonly state = inject(ChildFeesState);
  protected readonly methodLabel = paymentMethodLabel;
  protected readonly receiptStatusLabel = receiptStatusLabel;
}
