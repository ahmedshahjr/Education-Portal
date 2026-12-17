import { DecimalPipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  inject,
  signal,
} from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { problemMessages } from '../../core/http/problem-details';
import {
  AccountLedgerDto,
  CampusDto,
  CampusesClient,
  FinancialStatementDto,
  FinancialStatementKind,
  FinancialStatementRowDto,
  FinancialStatementsClient,
} from '../../web-api-client';

/**
 * Financial reports (EDP-47): the trial balance, profit and loss or balance sheet for a period, for one campus or every
 * campus the user may view, and a row's account ledger. The server builds every figure from posted vouchers.
 */
@Component({
  selector: 'app-financial-reports-page',
  imports: [
    DecimalPipe,
    CalendarDatePipe,
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatDatepickerModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
  ],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './financial-reports.page.html',
  styleUrl: './financial-reports.page.css',
})
export class FinancialReportsPage {
  private readonly statements = inject(FinancialStatementsClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly fb = inject(FormBuilder);

  protected readonly kinds = Object.values(FinancialStatementKind);
  protected readonly campuses = signal<CampusDto[]>([]);
  protected readonly statement = signal<FinancialStatementDto | null>(null);
  protected readonly ledger = signal<AccountLedgerDto | null>(null);
  protected readonly errors = signal<string[]>([]);
  protected readonly loading = signal(false);

  protected readonly form = this.fb.nonNullable.group({
    kind: [
      FinancialStatementKind.TrialBalance as FinancialStatementKind,
      Validators.required,
    ],
    campusId: [''],
    from: [null as Date | null, Validators.required],
    to: [null as Date | null, Validators.required],
  });

  constructor() {
    this.campusesClient.getCampuses().subscribe({
      next: (campuses) => this.campuses.set(campuses),
      error: (error: unknown) => this.errors.set(problemMessages(error)),
    });
  }

  /** Builds the statement for the chosen kind and period. The server refuses a period that ends before it starts. */
  protected run(): void {
    this.errors.set([]);
    this.ledger.set(null);
    const value = this.form.getRawValue();
    if (this.form.invalid || !value.from || !value.to) {
      this.form.markAllAsTouched();
      return;
    }

    this.loading.set(true);
    this.statements
      .getStatement(
        undefined,
        value.campusId || undefined,
        value.kind,
        value.from,
        value.to,
      )
      .subscribe({
        next: (statement) => {
          this.statement.set(statement);
          this.loading.set(false);
        },
        error: (error: unknown) => {
          this.statement.set(null);
          this.errors.set(problemMessages(error));
          this.loading.set(false);
        },
      });
  }

  /** Opens the ledger of an account row for the same campus and period as the statement. */
  protected openLedger(row: FinancialStatementRowDto): void {
    const value = this.form.getRawValue();
    if (!value.from || !value.to) {
      return;
    }
    this.statements
      .getLedger(
        undefined,
        row.accountId,
        value.campusId || undefined,
        value.from,
        value.to,
      )
      .subscribe({
        next: (ledger) => this.ledger.set(ledger),
        error: (error: unknown) => this.errors.set(problemMessages(error)),
      });
  }

  protected closeLedger(): void {
    this.ledger.set(null);
  }
}
