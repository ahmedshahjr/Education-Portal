import { DecimalPipe } from '@angular/common';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import {
  ChangeDetectionStrategy,
  Component,
  inject,
  signal,
} from '@angular/core';
import {
  FormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { problemMessages } from '../../core/http/problem-details';
import {
  AccountingClient,
  CampusDto,
  CampusesClient,
  PayoutReconciliationDto,
  RecordBankPayoutCommand,
} from '../../web-api-client';
import { utcDay } from './financial-reports.logic';
import { requestedCampusId } from '../../shared/components/campus-filter/requested-campus';

/** Maximum length of a payout reference. Mirrors the server rule in BankPayout.ReferenceMaxLength (EDP-47). */
const REFERENCE_MAX_LENGTH = 60;

/**
 * Bank and gateway payout reconciliation (EDP-47): records the payouts a bank or gateway reports as paid, and shows whether
 * they match the payouts booked out of the clearing account. The drift is zero when they agree.
 */
@Component({
  selector: 'app-bank-reconciliation-page',
  imports: [
    MatTableModule,
    CalendarDatePipe,
    DecimalPipe,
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
  templateUrl: './bank-reconciliation.page.html',
  styleUrl: './bank-reconciliation.page.css',
})
export class BankReconciliationPage {
  private readonly accounting = inject(AccountingClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly fb = inject(FormBuilder);

  /** The bank and gateway clearing account of the standard chart. Mirrors GetPayoutReconciliationQueryHandler.ClearingCode. */
  protected readonly clearingAccount = '1102';
  /** The day and campus of the reconciliation on screen, which the form may have moved on from. */
  protected readonly checked = signal<{ asAt: Date; campusName?: string } | null>(null);
  protected readonly referenceMaxLength = REFERENCE_MAX_LENGTH;
  protected readonly campuses = signal<CampusDto[]>([]);
  protected readonly result = signal<PayoutReconciliationDto | null>(null);
  protected readonly errors = signal<string[]>([]);
  protected readonly saved = signal(false);
  protected readonly loading = signal(false);

  protected readonly checkForm = this.fb.nonNullable.group({
    campusId: [requestedCampusId() ?? ''],
    asAt: [null as Date | null, Validators.required],
  });

  protected readonly payoutForm = this.fb.nonNullable.group({
    campusId: ['', Validators.required],
    reference: [
      '',
      [
        Validators.required,
        Validators.maxLength(REFERENCE_MAX_LENGTH),
      ],
    ],
    paidOn: [null as Date | null, Validators.required],
    amount: [0, [Validators.required, Validators.min(0.01)]],
  });

  constructor() {
    this.campusesClient.getCampuses().subscribe({
      next: (campuses) => this.campuses.set(campuses),
      error: (error: unknown) => this.errors.set(problemMessages(error)),
    });
  }

  /** Reads the reconciliation as at the chosen day, for one campus or every campus the user may view. */
  protected check(): void {
    this.errors.set([]);
    this.saved.set(false);
    const value = this.checkForm.getRawValue();
    if (this.checkForm.invalid || !value.asAt) {
      this.checkForm.markAllAsTouched();
      return;
    }

    this.loading.set(true);
    const asked = {
      asAt: value.asAt,
      campusName: this.campuses().find((campus) => campus.id === value.campusId)?.name,
    };
    this.accounting
      .getReconciliation(
        undefined,
        value.campusId || undefined,
        utcDay(value.asAt),
      )
      .subscribe({
        next: (result) => {
          this.checked.set(asked);
          this.result.set(result);
          this.loading.set(false);
        },
        error: (error: unknown) => {
          this.result.set(null);
          this.errors.set(problemMessages(error));
          this.loading.set(false);
        },
      });
  }

  /** Records a payout from a statement. The server refuses a reference that is already recorded in the school. */
  protected recordPayout(): void {
    this.errors.set([]);
    this.saved.set(false);
    const value = this.payoutForm.getRawValue();
    if (this.payoutForm.invalid || !value.paidOn) {
      this.payoutForm.markAllAsTouched();
      return;
    }

    this.loading.set(true);
    this.accounting
      .recordPayout(
        new RecordBankPayoutCommand({
          campusId: value.campusId,
          reference: value.reference.trim(),
          paidOn: value.paidOn,
          amount: value.amount,
        }),
      )
      .subscribe({
        next: () => {
          this.loading.set(false);
          this.saved.set(true);
          this.payoutForm.reset({
            campusId: value.campusId,
            reference: '',
            paidOn: null,
            amount: 0,
          });
        },
        error: (error: unknown) => {
          this.errors.set(problemMessages(error));
          this.loading.set(false);
        },
      });
  }
}
