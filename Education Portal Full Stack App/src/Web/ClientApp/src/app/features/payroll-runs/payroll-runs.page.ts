import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { DOCUMENT } from '@angular/common';
import { DecimalPipe, NgTemplateOutlet } from '@angular/common';
import { FormBuilder, FormGroupDirective, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { RouterLink } from '@angular/router';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { problemMessages } from '../../core/http/problem-details';
import { RightsService } from '../../core/rights/rights.service';
import { dateKey, fromApiDate } from '../academic-calendar/academic-calendar.logic';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { saveFile } from '../../shared/files/save-file';
import { ToastService } from '../../shared/services/toast.service';
import {
  AccessRight,
  CampusesClient,
  CampusDto,
  ModuleCode,
  PayrollBankFileFormat,
  PayrollRunDetailDto,
  PayrollRunStatus,
  PayrollRunsClient,
  PayrollRunSummaryDto,
  PayrollLineDto,
  PreparePayrollRunCommand,
} from '../../web-api-client';

/**
 * HR & Payroll: the monthly payroll runs of a campus (EDP-59). A run is prepared by one person, approved by a second one,
 * and then immutable. From a run the screen shows each staff member's pay, and offers the payslip of each person and the bank
 * transfer file once the run is approved. The server checks the module, the rights, the campus and the segregation of duties
 * on every request; this screen only hides what the user may not do.
 */
@Component({
  selector: 'app-payroll-runs-page',
  imports: [
    MatTableModule,
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatDatepickerModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    RouterLink,
    CalendarDatePipe,
    DecimalPipe,
    NgTemplateOutlet,
    EmptyStateComponent,
    LoadingStateComponent,
    PageHeaderComponent,
  ],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './payroll-runs.page.html',
  styleUrl: './payroll-runs.page.css',
})
export class PayrollRunsPage {
  private readonly runsClient = inject(PayrollRunsClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly rights = inject(RightsService);
  private readonly toast = inject(ToastService);
  private readonly formBuilder = inject(FormBuilder);
  private readonly document = inject(DOCUMENT);

  protected readonly noStaffRecord = $localize`:@@payrollRuns.noStaffRecord:Account without a staff record`;
  protected readonly campuses = signal<readonly CampusDto[]>([]);
  /** The campus whose runs are listed. Set to the first campus the user may view once the campuses are loaded. */
  protected readonly selectedCampusId = signal<string | null>(null);
  protected readonly runs = signal<readonly PayrollRunSummaryDto[] | null>(null);
  /** The run open in the detail view, or null when no run is open. */
  protected readonly openRun = signal<PayrollRunDetailDto | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly busy = signal(false);

  protected readonly campusOptions = computed(() => this.campuses().map((campus) => ({ id: campus.id, name: campus.name })));
  protected readonly approved = PayrollRunStatus.Approved;
  protected readonly draft = PayrollRunStatus.Draft;
  protected readonly disbursed = PayrollRunStatus.Disbursed;
  /** The states a run can be filtered by. */
  protected readonly statusOptions: readonly PayrollRunStatus[] = [PayrollRunStatus.Draft, PayrollRunStatus.Approved, PayrollRunStatus.Disbursed];

  /** Ends a request that failed: the controls come back and the problem is shown. */
  private readonly failed = (error: unknown): void => {
    this.busy.set(false);
    this.toast.error(error);
  };

  protected readonly prepareForm = this.formBuilder.nonNullable.group({
    campusId: ['', Validators.required],
    billingMonth: [null as Date | null, Validators.required],
  });

  /** The filters of the list: a billing month (any day of it) and a state. Every change asks the server again. */
  protected readonly filterForm = this.formBuilder.nonNullable.group({
    month: [null as Date | null],
    status: [null as PayrollRunStatus | null],
  });

  constructor() {
    this.filterForm.valueChanges.pipe(takeUntilDestroyed()).subscribe(() => this.load());
    this.campusesClient.getCampuses().subscribe({
      next: (campuses) => {
        this.campuses.set(campuses);
        const first = campuses.find((campus) => this.rights.can(ModuleCode.HrPayroll, AccessRight.View, campus.id)) ?? campuses[0];
        this.selectedCampusId.set(first?.id ?? null);
        this.prepareForm.patchValue({ campusId: first?.id ?? '' });
        this.load();
      },
      error: (error: unknown) => {
        this.campuses.set([]);
        this.loadError.set(problemMessages(error)[0]);
      },
    });
  }

  protected canPrepare(): boolean {
    return this.rights.can(ModuleCode.HrPayroll, AccessRight.Create);
  }

  protected canApprove(run: Pick<PayrollRunSummaryDto, 'campusId' | 'canApprove'>): boolean {
    return run.canApprove && this.rights.can(ModuleCode.HrPayroll, AccessRight.Approve, run.campusId);
  }

  /** The accountant marks an approved run as paid out (EDP-59). A disbursed run is never disbursed again. */
  protected canDisburse(run: PayrollRunSummaryDto | PayrollRunDetailDto): boolean {
    return run.status === PayrollRunStatus.Approved && this.rights.can(ModuleCode.HrPayroll, AccessRight.Export, run.campusId);
  }

  protected canExportBankFile(run: PayrollRunSummaryDto | PayrollRunDetailDto): boolean {
    return this.isLocked(run) && this.rights.can(ModuleCode.HrPayroll, AccessRight.Export, run.campusId);
  }

  protected canDownloadPayslips(run: PayrollRunSummaryDto | PayrollRunDetailDto): boolean {
    return this.isLocked(run) && this.rights.can(ModuleCode.HrPayroll, AccessRight.View, run.campusId);
  }

  protected canViewPayslips(run: PayrollRunDetailDto): boolean {
    return this.isLocked(run) && this.rights.can(ModuleCode.HrPayroll, AccessRight.View, run.campusId);
  }

  /** An approved or disbursed run is final: it has payslips and a bank file. */
  private isLocked(run: { status: PayrollRunStatus }): boolean {
    return run.status === PayrollRunStatus.Approved || run.status === PayrollRunStatus.Disbursed;
  }

  /** The billing month as a calendar day (the API sends midnight UTC, see fromApiDate). */
  protected monthOf(run: PayrollRunSummaryDto | PayrollRunDetailDto): Date {
    return fromApiDate(run.billingMonth);
  }

  protected campusName(campusId: string): string {
    return this.campuses().find((campus) => campus.id === campusId)?.name ?? '';
  }

  protected clearFilters(): void {
    this.filterForm.reset();
  }

  protected statusLabel(status: PayrollRunStatus): string {
    switch (status) {
      case PayrollRunStatus.Approved:
        return $localize`:@@payrollRuns.status.approved:Approved`;
      case PayrollRunStatus.Disbursed:
        return $localize`:@@payrollRuns.status.disbursed:Disbursed`;
      default:
        return $localize`:@@payrollRuns.status.draft:Draft`;
    }
  }


  protected selectCampus(campusId: string): void {
    this.selectedCampusId.set(campusId);
    this.openRun.set(null);
    this.load();
  }

  protected load(): void {
    const campusId = this.selectedCampusId();
    if (!campusId) {
      this.runs.set([]);
      return;
    }
    this.loadError.set(null);
    const { month, status } = this.filterForm.getRawValue();
    // The first day of the chosen month at midnight UTC: the API reads the month from that instant.
    const billingMonth = month ? new Date(Date.UTC(month.getFullYear(), month.getMonth(), 1)) : undefined;
    this.runsClient.getRuns(campusId, status ?? undefined, billingMonth).subscribe({
      next: (runs) => this.runs.set(runs),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  protected open(run: PayrollRunSummaryDto): void {
    this.busy.set(true);
    this.runsClient.getRun(run.id).subscribe({
      next: (detail) => {
        this.busy.set(false);
        this.openRun.set(detail);
      },
      error: this.failed,
    });
  }

  protected closeRun(): void {
    this.openRun.set(null);
  }

  protected prepare(form: FormGroupDirective): void {
    if (this.prepareForm.invalid || this.busy()) {
      this.prepareForm.markAllAsTouched();
      return;
    }
    const value = this.prepareForm.getRawValue();
    const month = value.billingMonth ?? new Date();
    this.busy.set(true);
    this.runsClient
      .prepare(new PreparePayrollRunCommand({ campusId: value.campusId, billingMonth: new Date(month.getFullYear(), month.getMonth(), 1) }))
      .subscribe({
        next: () => {
          this.busy.set(false);
          // resetForm also clears the submitted state, so the empty month is not shown as missing after success
          form.resetForm({ campusId: value.campusId, billingMonth: null });
          this.toast.success($localize`:@@payrollRuns.prepared:The payroll run is prepared. A second person must approve it.`);
          this.selectCampus(value.campusId);
        },
        error: this.failed,
      });
  }

  protected approve(run: PayrollRunSummaryDto | PayrollRunDetailDto): void {
    this.busy.set(true);
    this.runsClient.approve(run.id).subscribe({
      next: () => {
        this.busy.set(false);
        this.toast.success($localize`:@@payrollRuns.approved:The payroll run is approved and is now final.`);
        this.openRun.set(null);
        this.load();
      },
      error: this.failed,
    });
  }

  protected disburse(run: PayrollRunSummaryDto | PayrollRunDetailDto): void {
    this.busy.set(true);
    this.runsClient.disburse(run.id).subscribe({
      next: () => {
        this.busy.set(false);
        this.toast.success($localize`:@@payrollRuns.disbursed:The payroll run is marked as disbursed.`);
        this.openRun.set(null);
        this.load();
      },
      error: this.failed,
    });
  }

  protected downloadBankFile(run: PayrollRunSummaryDto | PayrollRunDetailDto): void {
    this.busy.set(true);
    this.runsClient.getBankFile(run.id, PayrollBankFileFormat.GlobalDefault).subscribe({
      next: (file) => {
        this.busy.set(false);
        saveFile(this.document, file.data, `payroll-bank-${dateKey(this.monthOf(run)).slice(0, 7)}.csv`);
      },
      error: this.failed,
    });
  }

  /** All payslips of the run as one ZIP (EDP-59). */
  protected downloadAllPayslips(run: PayrollRunSummaryDto | PayrollRunDetailDto): void {
    this.busy.set(true);
    this.runsClient.getPayslips(run.id).subscribe({
      next: (file) => {
        this.busy.set(false);
        saveFile(this.document, file.data, `payslips-${dateKey(this.monthOf(run)).slice(0, 7)}.zip`);
      },
      error: this.failed,
    });
  }

  protected downloadPayslip(run: PayrollRunDetailDto, line: PayrollLineDto): void {
    this.busy.set(true);
    this.runsClient.getPayslip(run.id, line.staffId).subscribe({
      next: (file) => {
        this.busy.set(false);
        saveFile(this.document, file.data, `payslip-${line.staffName.replace(/\s+/g, '-').toLowerCase()}.pdf`);
      },
      error: this.failed,
    });
  }
}
