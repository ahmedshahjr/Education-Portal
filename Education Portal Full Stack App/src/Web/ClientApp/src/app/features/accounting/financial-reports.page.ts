import { DecimalPipe, DOCUMENT } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  inject,
  signal,
} from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { isPeriodOrdered, utcDay } from './financial-reports.logic';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { problemMessages } from '../../core/http/problem-details';
import { saveFile } from '../../shared/files/save-file';
import {
  AccountLedgerDto,
  CampusDto,
  CampusesClient,
  FinancialStatementDto,
  FinancialStatementKind,
  FinancialStatementRowDto,
  FinancialStatementsClient,
} from '../../web-api-client';
import { requestedCampusId } from '../../shared/components/campus-filter/requested-campus';

/**
 * Financial reports (EDP-47): the trial balance, profit and loss or balance sheet for a period, for one campus or every
 * campus the user may view, and a row's account ledger. The server builds every figure from posted vouchers.
 */
@Component({
  selector: 'app-financial-reports-page',
  imports: [
    MatTableModule,
    DecimalPipe,
    CalendarDatePipe,
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatDatepickerModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    RouterLink,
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
  private readonly route = inject(ActivatedRoute);
  private readonly document = inject(DOCUMENT);
  /** The account a chart row asked to see; its ledger opens once the statement loads (EDP-44). */
  private readonly focusAccountId = signal<string | null>(null);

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
    campusId: [requestedCampusId() ?? ''],
    from: [null as Date | null, Validators.required],
    to: [null as Date | null, Validators.required],
  });

  constructor() {
    this.campusesClient.getCampuses().subscribe({
      next: (campuses) => this.campuses.set(campuses),
      error: (error: unknown) => this.errors.set(problemMessages(error)),
    });

    const account = this.route.snapshot.queryParamMap.get('account');
    if (account) {
      this.focusAccountId.set(account);
      const today = new Date();
      const current = this.form.getRawValue();
      this.form.patchValue({
        from: current.from ?? new Date(today.getFullYear(), 0, 1),
        to: current.to ?? today,
      });
      this.run();
    }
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
    if (!isPeriodOrdered(value.from, value.to)) {
      this.errors.set([
        $localize`:@@accounting.periodOrder:The end date must be on or after the start date.`,
      ]);
      return;
    }

    this.loading.set(true);
    this.statements
      .getStatement(
        undefined,
        value.campusId || undefined,
        value.kind,
        utcDay(value.from),
        utcDay(value.to),
      )
      .subscribe({
        next: (statement) => {
          this.statement.set(statement);
          this.loading.set(false);
          this.openFocusedLedger(statement);
        },
        error: (error: unknown) => {
          this.statement.set(null);
          this.errors.set(problemMessages(error));
          this.loading.set(false);
        },
      });
  }

  /** Downloads the statement for the chosen kind and period as CSV (EDP-47). */
  protected exportCsv(): void {
    this.download('csv');
  }

  /** Downloads the statement as a PDF (EDP-47). */
  protected exportPdf(): void {
    this.download('pdf');
  }

  /** Downloads the statement as an Excel workbook (EDP-47). */
  protected exportExcel(): void {
    this.download('xlsx');
  }

  private download(format: 'csv' | 'pdf' | 'xlsx'): void {
    this.errors.set([]);
    const value = this.form.getRawValue();
    if (this.form.invalid || !value.from || !value.to) {
      this.form.markAllAsTouched();
      return;
    }
    if (!isPeriodOrdered(value.from, value.to)) {
      this.errors.set([
        $localize`:@@accounting.periodOrder:The end date must be on or after the start date.`,
      ]);
      return;
    }
    const args = [undefined, value.campusId || undefined, value.kind, utcDay(value.from), utcDay(value.to)] as const;
    const request =
      format === 'csv'
        ? this.statements.exportStatement(...args)
        : format === 'pdf'
          ? this.statements.exportStatementPdf(...args)
          : this.statements.exportStatementExcel(...args);
    // The file name uses the same UTC day as the request, so a zone east of UTC does not name the day before.
    const day = utcDay(value.from).toISOString().slice(0, 10);
    request.subscribe({
      next: (file) => saveFile(this.document, file.data, `${value.kind}-${day}.${format}`),
      error: (error: unknown) => this.errors.set(problemMessages(error)),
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
        utcDay(value.from),
        utcDay(value.to),
      )
      .subscribe({
        next: (ledger) => this.ledger.set(ledger),
        error: (error: unknown) => this.errors.set(problemMessages(error)),
      });
  }

  /** Opens the ledger of the account a chart row asked for, if the statement has it. */
  private openFocusedLedger(statement: FinancialStatementDto): void {
    const focus = this.focusAccountId();
    if (!focus) {
      return;
    }
    this.focusAccountId.set(null);
    const row = statement.rows.find((r) => r.accountId === focus);
    if (row) {
      this.openLedger(row);
    } else {
      this.errors.set([
        $localize`:@@accounting.noPostingsForAccount:This account has no posted vouchers in this period.`,
      ]);
    }
  }

  /** The campus of a ledger line; blank when the campus has since been deleted. */
  protected campusName(campusId: string | undefined): string {
    return this.campuses().find((campus) => campus.id === campusId)?.name ?? '';
  }

  protected closeLedger(): void {
    this.ledger.set(null);
  }
}
