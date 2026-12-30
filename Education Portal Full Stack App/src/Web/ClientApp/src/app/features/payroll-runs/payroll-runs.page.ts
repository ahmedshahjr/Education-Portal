import { ChangeDetectionStrategy, Component, computed, inject, signal, TemplateRef, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { DecimalPipe } from '@angular/common';
import { FormBuilder, FormGroupDirective, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { RouterLink } from '@angular/router';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { problemMessages } from '../../core/http/problem-details';
import { RightsService } from '../../core/rights/rights.service';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { ToastService } from '../../shared/services/toast.service';
import {
  AccessRight,
  CampusesClient,
  CampusDto,
  ModuleCode,
  PayrollRunStatus,
  PayrollRunsClient,
  PayrollRunSummaryDto,
  PreparePayrollRunCommand,
} from '../../web-api-client';
import { PayrollRunActionsComponent } from './payroll-run-actions.component';
import { billingMonthOf, payrollStatusLabel } from './payroll-runs.logic';

/**
 * HR & Payroll: the monthly payroll runs of a campus (EDP-59). A run is prepared by one person, approved by a second one,
 * and then immutable. Each run has its own page with the pay of each staff member. The server checks the module, the rights, the campus and the segregation of duties
 * on every request; this screen only hides what the user may not do.
 */
@Component({
  selector: 'app-payroll-runs-page',
  imports: [
    DataTableComponent,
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
    EmptyStateComponent,
    LoadingStateComponent,
    PageHeaderComponent,
    PayrollRunActionsComponent,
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

  protected readonly noStaffRecord = $localize`:@@payrollRuns.noStaffRecord:Account without a staff record`;
  protected readonly campuses = signal<readonly CampusDto[]>([]);
  /** The campus whose runs are listed. Set to the first campus the user may view once the campuses are loaded. */
  protected readonly selectedCampusId = signal<string | null>(null);
  protected readonly runs = signal<readonly PayrollRunSummaryDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly busy = signal(false);

  protected readonly campusOptions = computed(() => this.campuses().map((campus) => ({ id: campus.id, name: campus.name })));
  protected readonly disbursed = PayrollRunStatus.Disbursed;

  /** Ends a request that failed: the controls come back and the problem is shown. */
  private readonly failed = (error: unknown): void => {
    this.busy.set(false);
    this.toast.error(error);
  };

  protected readonly prepareForm = this.formBuilder.nonNullable.group({
    campusId: ['', Validators.required],
    billingMonth: [null as Date | null, Validators.required],
  });

  /** The billing month of the list (any day of it). Every change asks the server again. */
  protected readonly filterForm = this.formBuilder.nonNullable.group({
    month: [null as Date | null],
  });

  private readonly monthCell = viewChild.required<TemplateRef<DataTableCellContext<PayrollRunSummaryDto>>>('monthCell');
  private readonly grossCell = viewChild.required<TemplateRef<DataTableCellContext<PayrollRunSummaryDto>>>('grossCell');
  private readonly deductionsCell = viewChild.required<TemplateRef<DataTableCellContext<PayrollRunSummaryDto>>>('deductionsCell');
  private readonly netCell = viewChild.required<TemplateRef<DataTableCellContext<PayrollRunSummaryDto>>>('netCell');
  private readonly approvedByCell = viewChild.required<TemplateRef<DataTableCellContext<PayrollRunSummaryDto>>>('approvedByCell');
  private readonly statusCell = viewChild.required<TemplateRef<DataTableCellContext<PayrollRunSummaryDto>>>('statusCell');
  private readonly actionsCell = viewChild.required<TemplateRef<DataTableCellContext<PayrollRunSummaryDto>>>('actionsCell');

  protected readonly columns = computed<DataTableColumn<PayrollRunSummaryDto>[]>(() => [
    { key: 'month', header: $localize`:@@payrollRuns.column.month:Billing month`, valueFn: (r) => r.billingMonth.toISOString(), cell: this.monthCell() },
    { key: 'campus', header: $localize`:@@payrollRuns.column.campus:Campus`, valueFn: (r) => this.campusName(r.campusId) },
    { key: 'employees', header: $localize`:@@payrollRuns.column.employees:Employee count`, valueFn: (r) => r.employeeCount, align: 'right' },
    { key: 'gross', header: $localize`:@@payrollRuns.column.gross:Total gross`, valueFn: (r) => r.totalGross, align: 'right', cell: this.grossCell() },
    { key: 'deductions', header: $localize`:@@payrollRuns.column.deductions:Total deductions`, valueFn: (r) => r.totalDeductions, align: 'right', cell: this.deductionsCell() },
    { key: 'net', header: $localize`:@@payrollRuns.column.net:Total net`, valueFn: (r) => r.totalNet, align: 'right', cell: this.netCell() },
    { key: 'preparedBy', filter: true, header: $localize`:@@payrollRuns.column.preparedBy:Prepared by`, valueFn: (r) => r.preparedByName ?? this.noStaffRecord },
    { key: 'approvedBy', filter: true, header: $localize`:@@payrollRuns.column.approvedBy:Approved by`, valueFn: (r) => r.approvedAt ? (r.approvedByName ?? this.noStaffRecord) : $localize`:@@payrollRuns.notApproved:Not approved yet`, cell: this.approvedByCell() },
    { key: 'status', filter: true, header: $localize`:@@payrollRuns.column.status:Status`, valueFn: (r) => payrollStatusLabel(r.status), cell: this.statusCell() },
    { key: 'actions', header: $localize`:@@payrollRuns.column.actions:Actions`, sortable: false, cell: this.actionsCell() },
  ]);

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

  protected readonly statusLabel = payrollStatusLabel;
  protected readonly monthOf = billingMonthOf;

  protected campusName(campusId: string): string {
    return this.campuses().find((campus) => campus.id === campusId)?.name ?? '';
  }

  protected clearFilters(): void {
    this.filterForm.reset();
  }

  protected selectCampus(campusId: string): void {
    this.selectedCampusId.set(campusId);
    this.load();
  }

  protected load(): void {
    const campusId = this.selectedCampusId();
    if (!campusId) {
      this.runs.set([]);
      return;
    }
    this.loadError.set(null);
    const { month } = this.filterForm.getRawValue();
    // The first day of the chosen month at midnight UTC: the API reads the month from that instant.
    const billingMonth = month ? new Date(Date.UTC(month.getFullYear(), month.getMonth(), 1)) : undefined;
    this.runsClient.getRuns(campusId, undefined, billingMonth).subscribe({
      next: (runs) => this.runs.set(runs),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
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
}
