import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { RightsService } from '../../core/rights/rights.service';
import { LoanSettlementFormComponent } from './loan-settlement-form.component';
import { loadCampusesInto, loadStaffInto } from '../hr-shared/hr-lookups';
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
  EmployeeLoanStatus,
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
  imports: [MatTableModule, CalendarDatePipe, ReactiveFormsModule, MatButtonModule, MatCardModule, MatFormFieldModule, MatInputModule, MatSelectModule, LoanSettlementFormComponent],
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

  protected readonly statuses = [EmployeeLoanStatus.Pending, EmployeeLoanStatus.Active, EmployeeLoanStatus.Settled, EmployeeLoanStatus.Rejected];
  protected readonly maxPrincipal = LOAN_MAX_PRINCIPAL;
  protected readonly maxInstallments = LOAN_MAX_INSTALLMENTS;
  protected readonly maxLength = REASON_MAX_LENGTH;
  protected readonly campusList = signal<readonly CampusDto[]>([]);
  protected readonly staffList = signal<readonly UserDetailsDto[]>([]);
  protected readonly rows = signal<readonly EmployeeLoanDto[]>([]);
  protected readonly staffFilter = signal('');
  protected readonly visibleRows = computed(() => {
    const staffId = this.staffFilter();
    return staffId ? this.rows().filter((r) => r.staffId === staffId) : this.rows();
  });
  protected readonly openSchedule = signal<string | null>(null);
  protected readonly busy = signal(false);
  protected readonly canRequest = computed(() => this.rights.can(ModuleCode.HrPayroll, AccessRight.Create));
  protected readonly canDecide = computed(() => this.rights.can(ModuleCode.HrPayroll, AccessRight.Approve));

  protected readonly view = this.fb.nonNullable.group({
    campusId: ['', [Validators.required]],
    status: [''],
    staffId: [''],
  });

  protected readonly form = this.fb.nonNullable.group({
    staffId: ['', [Validators.required]],
    principal: [0, [Validators.required, Validators.min(0.01), Validators.max(LOAN_MAX_PRINCIPAL)]],
    installmentCount: [1, [Validators.required, Validators.min(1), Validators.max(LOAN_MAX_INSTALLMENTS)]],
    startMonth: [new Date().toISOString().slice(0, 7), [Validators.required]],
    reason: ['', [Validators.required, Validators.maxLength(REASON_MAX_LENGTH)]],
  });

  constructor() {
    loadCampusesInto(this.campuses, this.toast, this.campusList, this.view.controls.campusId);
    loadStaffInto(this.people, this.toast, this.staffList);
    this.view.controls.campusId.valueChanges.subscribe(() => this.load());
    this.view.controls.status.valueChanges.subscribe(() => this.load());
    this.view.controls.staffId.valueChanges.subscribe((id) => this.staffFilter.set(id));
    this.load();
  }

  protected load(): void {
    const { campusId, status } = this.view.getRawValue();
    if (!campusId) {
      this.rows.set([]);
      return;
    }
    this.loans.getLoans(undefined, campusId, (status || undefined) as EmployeeLoanStatus | undefined).subscribe({
      next: (list) => this.rows.set(list),
      error: (error: unknown) => this.toast.error(error),
    });
  }

  /** The campus the list shows. Every loan in it belongs to this campus, so one name serves every row. */
  protected campusName(): string {
    const id = this.view.controls.campusId.value;
    return this.campusList().find((c) => c.id === id)?.name ?? '';
  }

  protected statusLabel(status: EmployeeLoanStatus): string {
    return employeeLoanStatusLabel(status);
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
