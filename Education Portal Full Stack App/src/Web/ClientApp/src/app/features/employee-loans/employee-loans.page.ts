import { ChangeDetectionStrategy, Component, computed, inject, signal, TemplateRef, viewChild } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { RightsService } from '../../core/rights/rights.service';
import { LoanSettlementFormComponent } from './loan-settlement-form.component';
import { loadCampusesInto, loadStaffInto } from '../hr-shared/hr-lookups';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { employeeLoanAdjustmentLabel, employeeLoanStatusLabel } from '../../shared/labels/loan-labels';
import { ToastService } from '../../shared/services/toast.service';
import {
  AccessRight,
  CampusDto,
  CampusesClient,
  DecideEmployeeLoanCommand,
  EmployeeLoanAdjustmentType,
  EmployeeLoanClient,
  EmployeeLoanDto,
  EmployeeLoanInstallmentDto,
  ModuleCode,
  RequestEmployeeLoanCommand,
  UserDetailsClient,
  UserDetailsDto,
} from '../../web-api-client';

/** The server's limits (EmployeeLoan.MaxPrincipal, MaxInstallments, ReasonMaxLength), mirrored so a wrong value shows first (EDP-58). */
export const LOAN_MAX_PRINCIPAL = 10_000_000;
export const LOAN_MAX_INSTALLMENTS = 120;
const REASON_MAX_LENGTH = 500;

/**
 * Employee loans of one campus (HR & Payroll, EDP-58): the loans with their balance, a form to request a loan (Create right),
 * approve or reject buttons for pending loans (Approve right) and the repayment schedule of each loan. The server decides what
 * the user may do; the page follows the user's rights and mirrors the server's checks.
 */
@Component({
  selector: 'app-employee-loans-page',
  imports: [DataTableComponent, CalendarDatePipe, ReactiveFormsModule, MatButtonModule, MatCardModule, MatFormFieldModule, MatInputModule, MatSelectModule, LoanSettlementFormComponent],
  templateUrl: './employee-loans.page.html',
  styleUrl: './employee-loans.page.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EmployeeLoansPage {
  private readonly loans = inject(EmployeeLoanClient);
  private readonly campuses = inject(CampusesClient);
  private readonly people = inject(UserDetailsClient);
  private readonly rights = inject(RightsService);
  private readonly toast = inject(ToastService);
  private readonly fb = inject(FormBuilder);

  protected readonly maxPrincipal = LOAN_MAX_PRINCIPAL;
  protected readonly maxInstallments = LOAN_MAX_INSTALLMENTS;
  protected readonly maxLength = REASON_MAX_LENGTH;
  protected readonly campusList = signal<readonly CampusDto[]>([]);
  protected readonly staffList = signal<readonly UserDetailsDto[]>([]);
  protected readonly rows = signal<readonly EmployeeLoanDto[]>([]);
  protected readonly openSchedule = signal<string | null>(null);
  /** The loan whose schedule is shown below the list, or none. A list, so that another loan gets a fresh settlement form. */
  protected readonly openLoans = computed(() => this.rows().filter((loan) => loan.id === this.openSchedule()));
  protected readonly busy = signal(false);
  protected readonly canRequest = computed(() => this.rights.can(ModuleCode.HrPayroll, AccessRight.Create));
  protected readonly canDecide = computed(() => this.rights.can(ModuleCode.HrPayroll, AccessRight.Approve));

  protected readonly view = this.fb.nonNullable.group({
    campusId: ['', [Validators.required]],
  });

  protected readonly form = this.fb.nonNullable.group({
    staffId: ['', [Validators.required]],
    principal: [0, [Validators.required, Validators.min(0.01), Validators.max(LOAN_MAX_PRINCIPAL)]],
    installmentCount: [1, [Validators.required, Validators.min(1), Validators.max(LOAN_MAX_INSTALLMENTS)]],
    startMonth: [new Date().toISOString().slice(0, 7), [Validators.required]],
    reason: ['', [Validators.required, Validators.maxLength(REASON_MAX_LENGTH)]],
  });

  private readonly recoveredCell = viewChild.required<TemplateRef<DataTableCellContext<EmployeeLoanDto>>>('recoveredCell');
  private readonly actionsCell = viewChild.required<TemplateRef<DataTableCellContext<EmployeeLoanDto>>>('actionsCell');

  protected readonly columns = computed<DataTableColumn<EmployeeLoanDto>[]>(() => [
    { key: 'number', header: $localize`:@@employeeLoans.col.number:Loan #`, valueFn: (r) => r.loanNumber },
    { key: 'employee', filter: true, header: $localize`:@@employeeLoans.col.employee:Employee`, valueFn: (r) => r.staffName },
    { key: 'campus', header: $localize`:@@employeeLoans.col.campus:Campus`, valueFn: (r) => this.campusName() },
    { key: 'principal', header: $localize`:@@employeeLoans.col.principal:Principal`, valueFn: (r) => r.principal, align: 'right' },
    { key: 'instalments', header: $localize`:@@employeeLoans.col.instalments:Instalments`, valueFn: (r) => r.installmentCount, align: 'right' },
    { key: 'recovered', header: $localize`:@@employeeLoans.col.recovered:Recovered`, valueFn: (r) => `${this.recoveredCount(r)} / ${r.installmentCount}`, cell: this.recoveredCell() },
    { key: 'balance', header: $localize`:@@employeeLoans.col.balance:Remaining balance`, valueFn: (r) => r.remainingBalance, align: 'right' },
    { key: 'status', filter: true, header: $localize`:@@employeeLoans.col.status:Status`, valueFn: (r) => employeeLoanStatusLabel(r.status) },
    { key: 'actions', header: $localize`:@@employeeLoans.col.actions:Actions`, sortable: false, stickyEnd: true, cell: this.actionsCell() },
  ]);

  private readonly dueMonthCell = viewChild.required<TemplateRef<DataTableCellContext<EmployeeLoanInstallmentDto>>>('dueMonthCell');
  private readonly payrollMonthCell = viewChild.required<TemplateRef<DataTableCellContext<EmployeeLoanInstallmentDto>>>('payrollMonthCell');

  protected readonly scheduleColumns = computed<DataTableColumn<EmployeeLoanInstallmentDto>[]>(() => [
    { key: 'number', header: $localize`:@@employeeLoans.schedule.number:No.`, valueFn: (i) => i.number },
    { key: 'month', header: $localize`:@@employeeLoans.schedule.month:Due month`, valueFn: (i) => i.dueMonth.toISOString(), cell: this.dueMonthCell() },
    { key: 'amount', header: $localize`:@@employeeLoans.schedule.amount:Amount`, valueFn: (i) => i.amount, align: 'right' },
    { key: 'state', filter: true, header: $localize`:@@employeeLoans.schedule.state:State`, valueFn: (i) => (i.isRecovered ? $localize`:@@employeeLoans.schedule.recovered:Recovered` : $localize`:@@employeeLoans.schedule.pending:Pending`) },
    { key: 'payroll', header: $localize`:@@employeeLoans.schedule.payroll:Payroll month`, valueFn: (i) => i.payrollMonth?.toISOString() ?? '', cell: this.payrollMonthCell() },
  ]);

  constructor() {
    loadCampusesInto(this.campuses, this.toast, this.campusList, this.view.controls.campusId);
    loadStaffInto(this.people, this.toast, this.staffList);
    this.view.controls.campusId.valueChanges.subscribe(() => this.load());
    this.load();
  }

  protected load(): void {
    const { campusId } = this.view.getRawValue();
    if (!campusId) {
      this.rows.set([]);
      return;
    }
    this.loans.getLoans(undefined, campusId, undefined).subscribe({
      next: (list) => this.rows.set(list),
      error: (error: unknown) => this.toast.error(error),
    });
  }

  /** The campus the list shows. Every loan in it belongs to this campus, so one name serves every row. */
  protected campusName(): string {
    const id = this.view.controls.campusId.value;
    return this.campusList().find((c) => c.id === id)?.name ?? '';
  }

  protected adjustmentLabel(type: EmployeeLoanAdjustmentType): string {
    return employeeLoanAdjustmentLabel(type);
  }

  protected recoveredCount(row: EmployeeLoanDto): number {
    return row.installments.filter((i) => i.isRecovered).length;
  }

  protected toggleSchedule(row: EmployeeLoanDto): void {
    this.openSchedule.update((current) => (current === row.id ? null : row.id));
  }

  protected request(): void {
    if (this.form.invalid || this.view.invalid || this.busy()) {
      this.form.markAllAsTouched();
      return;
    }
    const { campusId } = this.view.getRawValue();
    const value = this.form.getRawValue();
    this.busy.set(true);
    this.loans
      .requestLoan(undefined, new RequestEmployeeLoanCommand({
        staffId: value.staffId,
        campusId,
        principal: value.principal,
        installmentCount: value.installmentCount,
        startRecoveryMonth: new Date(`${value.startMonth}-01`),
        reason: value.reason.trim(),
      }))
      .subscribe({
        next: () => {
          this.busy.set(false);
          this.form.reset({ staffId: '', principal: 0, installmentCount: 1, startMonth: new Date().toISOString().slice(0, 7), reason: '' });
          this.load();
        },
        error: (error: unknown) => {
          this.busy.set(false);
          this.toast.error(error);
        },
      });
  }

  protected decide(row: EmployeeLoanDto, approve: boolean): void {
    if (this.busy()) {
      return;
    }
    this.busy.set(true);
    this.loans.decide(row.id, undefined, new DecideEmployeeLoanCommand({ loanId: row.id, approve })).subscribe({
      next: () => {
        this.busy.set(false);
        this.load();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.toast.error(error);
      },
    });
  }
}
