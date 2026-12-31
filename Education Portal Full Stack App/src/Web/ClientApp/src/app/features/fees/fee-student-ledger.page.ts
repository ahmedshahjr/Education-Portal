import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { problemMessages } from '../../core/http/problem-details';
import { DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { FeeLedgerEntryDto, FeeStudentLedgerClient, FeeStudentLedgerDto } from '../../web-api-client';
import { formatFeeMoney } from './fee-money';
import { ledgerKindLabel } from './fee-student-ledger.logic';

/**
 * The fee ledger of one student (EDP-42 View Ledger), opened from a row of the aging report: invoices, receipts and reversals
 * with the running balance. Read only. The student is identified by the admission number, the same as the aging report.
 */
@Component({
  selector: 'app-fee-student-ledger-page',
  imports: [MatButtonModule, MatCardModule, RouterLink, DataTableComponent, EmptyStateComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './fee-student-ledger.page.html',
  styleUrl: './fee-student-ledger.page.css',
})
export class FeeStudentLedgerPage {
  private readonly route = inject(ActivatedRoute);
  private readonly ledgerClient = inject(FeeStudentLedgerClient);

  protected readonly ledger = signal<FeeStudentLedgerDto | null>(null);
  protected readonly loadError = signal<string | null>(null);

  protected readonly columns: DataTableColumn<FeeLedgerEntryDto>[] = [
    { key: 'date', header: $localize`:@@fees.ledger.date:Date`, valueFn: (e) => e.date.toISOString().slice(0, 10), sortable: true },
    { key: 'kind', filter: true, header: $localize`:@@fees.ledger.kind:Entry`, valueFn: (e) => ledgerKindLabel(e.kind) },
    { key: 'reference', header: $localize`:@@fees.ledger.reference:Number`, valueFn: (e) => e.reference, sortable: true },
    { key: 'debit', header: $localize`:@@fees.ledger.debit:Debit`, valueFn: (e) => this.money(e.debit), sortable: true, align: 'right' },
    { key: 'credit', header: $localize`:@@fees.ledger.credit:Credit`, valueFn: (e) => this.money(e.credit), sortable: true, align: 'right' },
    { key: 'balance', header: $localize`:@@fees.ledger.balance:Balance`, valueFn: (e) => this.money(e.runningBalance), sortable: true, align: 'right' },
  ];

  protected money(amount: number): string {
    return formatFeeMoney(amount, this.ledger());
  }

  constructor() {
    const studentId = this.route.snapshot.paramMap.get('studentId') ?? '';
    this.ledgerClient.getFeeStudentLedger(studentId).subscribe({
      next: (result) => this.ledger.set(result),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }
}
