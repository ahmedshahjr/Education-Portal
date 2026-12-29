import { DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, input } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { MyChildFeesDto } from '../../web-api-client';
import { ChildFeesState } from './child-fees-state';
import { invoiceStatusClass, invoiceStatusLabel, paymentMethodLabel } from './fee-labels';

/** The invoices with their filters, and one invoice opened read only (EDP-66). */
@Component({
  selector: 'app-child-invoices',
  imports: [CalendarDatePipe, DecimalPipe, MatButtonModule, MatFormFieldModule, MatSelectModule, EmptyStateComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './child-invoices.component.html',
  styleUrl: './my-children.page.css',
})
export class ChildInvoicesComponent {
  readonly data = input.required<MyChildFeesDto>();
  protected readonly state = inject(ChildFeesState);
  protected readonly statusLabel = invoiceStatusLabel;
  protected readonly statusClass = invoiceStatusClass;
  protected readonly methodLabel = paymentMethodLabel;
}
