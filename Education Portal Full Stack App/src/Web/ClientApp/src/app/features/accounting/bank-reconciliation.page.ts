import { DecimalPipe } from '@angular/common';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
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
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { problemMessages } from '../../core/http/problem-details';
import { MODULE_CODES } from '../../core/modules/modules.service';
import { RightsService } from '../../core/rights/rights.service';
import { FORM_DIALOG } from '../../shared/components/entity-form/form-dialog.component';
import {
  AccessRight,
  AccountingClient,
  CampusDto,
  CampusesClient,
  PayoutReconciliationDto,
} from '../../web-api-client';
import { BankPayoutDialog, BankPayoutDialogData } from './bank-payout.dialog';
import { utcDay } from './financial-reports.logic';
import { requestedCampusId } from '../../shared/components/campus-filter/requested-campus';
import { CreateFabComponent } from '../../shared/components/create-fab/create-fab.component';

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
    CreateFabComponent,],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './bank-reconciliation.page.html',
  styleUrl: './bank-reconciliation.page.css',
})
export class BankReconciliationPage {
  protected readonly fabModule = MODULE_CODES.accounting;
  private readonly accounting = inject(AccountingClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly fb = inject(FormBuilder);
  private readonly dialog = inject(MatDialog);
  private readonly rights = inject(RightsService);

  /** Whether the user may record a payout on any campus; the server checks the payout's own campus. */
  protected readonly canRecord = computed(() => this.rights.can(MODULE_CODES.accounting, AccessRight.Create));

  /** The bank and gateway clearing account of the standard chart. Mirrors GetPayoutReconciliationQueryHandler.ClearingCode. */
  protected readonly clearingAccount = '1102';
  /** The day and campus of the reconciliation on screen, which the form may have moved on from. */
  protected readonly checked = signal<{ asAt: Date; campusName?: string } | null>(null);
  protected readonly campuses = signal<CampusDto[]>([]);
  protected readonly result = signal<PayoutReconciliationDto | null>(null);
  protected readonly errors = signal<string[]>([]);
  protected readonly loading = signal(false);

  protected readonly checkForm = this.fb.nonNullable.group({
    campusId: [requestedCampusId() ?? ''],
    asAt: [null as Date | null, Validators.required],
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

  /** Records a payout from a statement, on the campus being checked unless another is chosen. */
  protected recordPayout(): void {
    this.dialog.open<BankPayoutDialog, BankPayoutDialogData, boolean>(BankPayoutDialog, {
      ...FORM_DIALOG,
      data: { campuses: this.campuses(), campusId: this.checkForm.controls.campusId.value },
    });
  }
}
