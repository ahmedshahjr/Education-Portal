import { DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { MatTableModule } from '@angular/material/table';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { employeeLoanAdjustmentLabel, employeeLoanStatusLabel } from '../../shared/labels/loan-labels';
import { problemMessages } from '../../core/http/problem-details';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { ToastService } from '../../shared/services/toast.service';
import { EmployeeLoanAdjustmentType, EmployeeLoanClient, EmployeeLoanDto, EmployeeLoanStatus } from '../../web-api-client';

/**
 * The signed-in staff member's own loans (EDP-58 self-service): each loan with its balance and repayment schedule. The server
 * reads only the account's own loans, so this page needs no right, only the HR & Payroll module.
 */
@Component({
  selector: 'app-my-loans-page',
  imports: [MatTableModule, CalendarDatePipe, DecimalPipe, MatCardModule, EmptyStateComponent, LoadingStateComponent],
  templateUrl: './my-loans.page.html',
  styleUrl: './my-loans.page.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MyLoansPage {
  private readonly client = inject(EmployeeLoanClient);
  private readonly toast = inject(ToastService);

  /** The loans, newest first; null until the list loads. */
  protected readonly loans = signal<readonly EmployeeLoanDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loans.set(null);
    this.loadError.set(null);
    this.client.getOwnLoans().subscribe({
      next: (loans) => this.loans.set(loans),
      error: (error: unknown) => {
        this.loadError.set(problemMessages(error)[0]);
        this.toast.error(error);
      },
    });
  }

  protected adjustmentLabel(type: EmployeeLoanAdjustmentType): string {
    return employeeLoanAdjustmentLabel(type);
  }

  /** Shows amounts with the decimals of the school's currency. */
  protected amountFormat(loan: EmployeeLoanDto): string {
    return `1.${loan.currencyDecimals}-${loan.currencyDecimals}`;
  }

  protected statusLabel(status: EmployeeLoanStatus): string {
    return employeeLoanStatusLabel(status);
  }
}
