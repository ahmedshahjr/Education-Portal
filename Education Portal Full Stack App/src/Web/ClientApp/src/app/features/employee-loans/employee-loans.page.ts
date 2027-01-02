import { ChangeDetectionStrategy, Component, computed, inject, signal, TemplateRef, viewChild } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { RightsService } from '../../core/rights/rights.service';
import { LoanRequestData, LoanRequestDialog } from './loan-request.dialog';
import { LoanSettlementData, LoanSettlementDialog } from './loan-settlement.dialog';
import { loadCampusesInto, loadStaffInto } from '../hr-shared/hr-lookups';
import { ConfirmationService } from '../../shared/components/confirm-dialog/confirmation.service';
import { FORM_DIALOG } from '../../shared/components/entity-form/form-dialog.component';
import { problemMessages } from '../../core/http/problem-details';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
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
  UserDetailsClient,
  UserDetailsDto,
} from '../../web-api-client';
import { CreateFabComponent } from '../../shared/components/create-fab/create-fab.component';

/**
 * Employee loans of one campus (HR & Payroll, EDP-58): the loans with their balance and repayment schedule. Requesting a
 * loan (Create right) and settling one (Approve right) open in a dialog, and approving or rejecting a pending loan (Approve
 * right) is asked about first. The server decides what the user may do; the page follows the user's rights.
 */
@Component({
  selector: 'app-employee-loans-page',
  imports: [DataTableComponent, EmptyStateComponent, CalendarDatePipe, ReactiveFormsModule, MatButtonModule, MatCardModule, MatFormFieldModule, MatSelectModule,
    CreateFabComponent,],
  templateUrl: './employee-loans.page.html',
  styleUrl: './employee-loans.page.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EmployeeLoansPage {
  protected readonly fabModule = ModuleCode.HrPayroll;
  private readonly loans = inject(EmployeeLoanClient);
  private readonly campuses = inject(CampusesClient);
  private readonly people = inject(UserDetailsClient);
  private readonly rights = inject(RightsService);
  private readonly toast = inject(ToastService);
  private readonly fb = inject(FormBuilder);
  private readonly dialog = inject(MatDialog);
  private readonly confirmation = inject(ConfirmationService);

  protected readonly campusList = signal<readonly CampusDto[]>([]);
  protected readonly staffList = signal<readonly UserDetailsDto[]>([]);
  protected readonly rows = signal<readonly EmployeeLoanDto[]>([]);
  protected readonly openSchedule = signal<string | null>(null);
  /** The loan whose schedule is shown below the list, or none. */
  protected readonly openLoans = computed(() => this.rows().filter((loan) => loan.id === this.openSchedule()));
  protected readonly busy = signal(false);
  protected readonly loading = signal(false);
  protected readonly loadError = signal<string | null>(null);
  protected readonly canRequest = computed(() => this.rights.can(ModuleCode.HrPayroll, AccessRight.Create));
  protected readonly canDecide = computed(() => this.rights.can(ModuleCode.HrPayroll, AccessRight.Approve));

  protected readonly view = this.fb.nonNullable.group({
    campusId: ['', [Validators.required]],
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
      this.loading.set(false);
      this.loadError.set(null);
      return;
    }
    this.loading.set(true);
    this.loadError.set(null);
    this.loans.getLoans(undefined, campusId, undefined).subscribe({
      next: (list) => {
        this.rows.set(list);
        this.loading.set(false);
      },
      error: (error: unknown) => {
        this.loading.set(false);
        this.loadError.set(problemMessages(error)[0]);
        this.toast.error(error);
      },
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

  /** Asks for the loan's details on the campus of the list, then lists the new loan. */
  protected request(): void {
    const { campusId } = this.view.getRawValue();
    if (!campusId) {
      return;
    }
    this.dialog
      .open<LoanRequestDialog, LoanRequestData, boolean>(LoanRequestDialog, {
        ...FORM_DIALOG,
        data: { campusId, campusName: this.campusName(), staff: this.staffList },
      })
      .afterClosed()
      .subscribe((saved) => this.reloadAfter(saved));
  }

  /** Records that the rest of an active loan was repaid outside its schedule. */
  protected settle(loan: EmployeeLoanDto): void {
    this.dialog
      .open<LoanSettlementDialog, LoanSettlementData, boolean>(LoanSettlementDialog, { ...FORM_DIALOG, data: loan })
      .afterClosed()
      .subscribe((saved) => this.reloadAfter(saved));
  }

  private reloadAfter(saved: boolean | undefined): void {
    if (saved) {
      this.load();
    }
  }

  /** A decision on a loan is final, so it is asked about first. */
  protected decide(row: EmployeeLoanDto, approve: boolean): void {
    this.confirmation
      .ask({
        kind: approve ? 'question' : 'warning',
        title: approve ? $localize`:@@employeeLoans.approve.title:Approve this loan?` : $localize`:@@employeeLoans.reject.title:Reject this loan?`,
        item: $localize`:@@employeeLoans.decide.item:Loan ${row.loanNumber}:number:, ${row.staffName}:staff:: ${row.principal}:principal:`,
        message: approve
          ? $localize`:@@employeeLoans.approve.message:The repayment schedule starts and payroll deducts its instalments. The decision cannot be changed.`
          : $localize`:@@employeeLoans.reject.message:The decision cannot be changed. A new loan must be requested instead.`,
        confirmLabel: approve ? $localize`:@@employeeLoans.action.approve:Approve` : $localize`:@@employeeLoans.action.reject:Reject`,
      })
      .subscribe((confirmed) => {
        if (confirmed) {
          this.sendDecision(row, approve);
        }
      });
  }

  private sendDecision(row: EmployeeLoanDto, approve: boolean): void {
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
