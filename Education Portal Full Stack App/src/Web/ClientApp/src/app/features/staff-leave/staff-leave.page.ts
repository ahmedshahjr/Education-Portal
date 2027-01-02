import { ChangeDetectionStrategy, Component, computed, inject, signal, TemplateRef, viewChild } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { LocalDatePipe } from '../../core/i18n/local-date.pipe';
import { problemMessages } from '../../core/http/problem-details';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { FORM_DIALOG } from '../../shared/components/entity-form/form-dialog.component';
import { RightsService } from '../../core/rights/rights.service';
import { staffTrackLabel } from '../hr-shared/hr-labels';
import { ToastService } from '../../shared/services/toast.service';
import {
  AccessRight,
  CampusDto,
  CampusesClient,
  LeaveApplicationDetailDto,
  LeaveApplicationDto,
  LeaveBalanceDto,
  LeaveClient,
  LeaveStatus,
  LeaveType,
  ModuleCode,
  UserDetailsClient,
  UserDetailsDto,
} from '../../web-api-client';
import { leaveStatusLabel, leaveTypeLabel } from '../../shared/labels/hr-labels';
import { requestedCampusId } from '../../shared/components/campus-filter/requested-campus';
import { LeaveBalanceTableComponent } from './leave-balance-table.component';
import { StaffLeaveAllowanceData, StaffLeaveAllowanceDialog } from './staff-leave-allowance.dialog';
import { LeaveAnswer, StaffLeaveAnswerData, StaffLeaveAnswerDialog } from './staff-leave-answer.dialog';
import { StaffLeaveApplyData, StaffLeaveApplyDialog } from './staff-leave-apply.dialog';
import { CreateFabComponent } from '../../shared/components/create-fab/create-fab.component';

/**
 * Staff leave of one campus (HR & Payroll, EDP-57): the applications on the campus, and buttons that open a dialog to apply
 * for leave (Create right), to decide or cancel one (Approve right) and to set an allowance (Edit right). The server decides
 * what the user may do; the page only follows the user's rights.
 */
@Component({
  selector: 'app-staff-leave-page',
  imports: [DataTableComponent, EmptyStateComponent, LeaveBalanceTableComponent, CalendarDatePipe, LocalDatePipe, ReactiveFormsModule, MatButtonModule, MatCardModule, MatFormFieldModule, MatInputModule, MatSelectModule,
    CreateFabComponent,],
  templateUrl: './staff-leave.page.html',
  styleUrl: './staff-leave.page.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StaffLeavePage {
  protected readonly fabModule = ModuleCode.HrPayroll;
  private readonly leave = inject(LeaveClient);
  private readonly campuses = inject(CampusesClient);
  private readonly people = inject(UserDetailsClient);
  private readonly rights = inject(RightsService);
  private readonly toast = inject(ToastService);
  private readonly fb = inject(FormBuilder);
  private readonly dialog = inject(MatDialog);

  protected readonly decidedByNoStaffRecord = $localize`:@@staffLeave.detail.noStaffRecord:Account without a staff record`;
  protected readonly campusList = signal<readonly CampusDto[]>([]);
  private readonly linkedCampusId = requestedCampusId();
  protected readonly staffList = signal<readonly UserDetailsDto[]>([]);
  protected readonly applications = signal<readonly LeaveApplicationDto[]>([]);
  protected readonly loading = signal(false);
  protected readonly loadError = signal<string | null>(null);
  protected readonly canApply = computed(() => this.rights.can(ModuleCode.HrPayroll, AccessRight.Create));
  protected readonly canDecide = computed(() => this.rights.can(ModuleCode.HrPayroll, AccessRight.Approve));
  protected readonly canSetAllowance = computed(() => this.rights.can(ModuleCode.HrPayroll, AccessRight.Edit));
  protected readonly balance = signal<readonly LeaveBalanceDto[]>([]);
  protected readonly balanceYear = new Date().getFullYear();

  readonly view = this.fb.nonNullable.group({
    campusId: ['', [Validators.required]],
    staffId: [''],
  });

  /** The dates the list covers: an empty value is every date (EDP-57). Status, type and track are filtered on the column headers. */
  protected readonly filters = this.fb.nonNullable.group({ from: [''], to: [''] });
  /** The leave shown in the detail card, or null. */
  protected readonly detail = signal<LeaveApplicationDetailDto | null>(null);
  private readonly datesCell = viewChild.required<TemplateRef<DataTableCellContext<LeaveApplicationDto>>>('datesCell');
  private readonly decideCell = viewChild.required<TemplateRef<DataTableCellContext<LeaveApplicationDto>>>('decideCell');
  private readonly detailsCell = viewChild.required<TemplateRef<DataTableCellContext<LeaveApplicationDto>>>('detailsCell');

  protected readonly columns = computed<DataTableColumn<LeaveApplicationDto>[]>(() => [
    { key: 'staff', header: $localize`:@@staffLeave.col.staff:Staff member`, valueFn: (r) => r.staffName },
    { key: 'campus', header: $localize`:@@staffLeave.col.campus:Campus`, valueFn: (r) => this.campusName(r.campusId) },
    { key: 'track', filter: true, header: $localize`:@@staffLeave.col.track:Track`, valueFn: (r) => this.trackLabel(r.track) },
    { key: 'type', filter: true, header: $localize`:@@staffLeave.col.type:Type`, valueFn: (r) => leaveTypeLabel(r.type) },
    { key: 'dates', header: $localize`:@@staffLeave.col.dates:Dates`, valueFn: (r) => r.startDate.toISOString(), cell: this.datesCell() },
    { key: 'days', header: $localize`:@@staffLeave.col.days:Billable days`, valueFn: (r) => r.billableDays, align: 'right' },
    { key: 'unpaid', header: $localize`:@@staffLeave.col.unpaid:Unpaid days`, valueFn: (r) => r.unpaidDays, align: 'right' },
    { key: 'reason', header: $localize`:@@staffLeave.col.reason:Reason`, valueFn: (r) => r.reason },
    { key: 'status', filter: true, header: $localize`:@@staffLeave.col.status:Status`, valueFn: (r) => leaveStatusLabel(r.status) },
    ...(this.canDecide() ? [{ key: 'decide', header: $localize`:@@staffLeave.col.decide:Decision`, sortable: false, cell: this.decideCell() }] : []),
    { key: 'details', header: $localize`:@@staffLeave.col.details:Details`, sortable: false, cell: this.detailsCell() },
  ]);

  constructor() {
    this.campuses.getCampuses().subscribe({
      next: (list) => {
        this.campusList.set(list);
        if (list.length > 0 && !this.view.controls.campusId.value) {
          this.view.controls.campusId.setValue((list.find((c) => c.id === this.linkedCampusId) ?? list[0]).id);
        }
      },
      error: (error: unknown) => this.toast.error(error),
    });
    this.people.getUserDetails(undefined).subscribe({
      next: (list) => this.staffList.set(list),
      error: (error: unknown) => this.toast.error(error),
    });
    this.view.valueChanges.subscribe(() => this.load());
    this.filters.valueChanges.subscribe(() => this.load());
    this.load();
  }

  protected load(): void {
    const { campusId } = this.view.getRawValue();
    if (!campusId) {
      this.applications.set([]);
      this.balance.set([]);
      this.loading.set(false);
      this.loadError.set(null);
      return;
    }
    this.loading.set(true);
    this.loadError.set(null);
    const filter = this.filters.getRawValue();
    this.leave
      .getLeave(
        undefined,
        campusId,
        undefined,
        undefined,
        undefined,
        filter.from ? new Date(filter.from) : undefined,
        filter.to ? new Date(filter.to) : undefined,
      )
      .subscribe({
        next: (rows) => {
          this.applications.set(rows);
          this.loading.set(false);
        },
        error: (error: unknown) => {
          this.loading.set(false);
          this.loadError.set(problemMessages(error)[0]);
          this.toast.error(error);
        },
      });
    this.loadBalance();
  }

  /** The balance of the staff member picked in the view, for the campus and year shown. */
  protected loadBalance(): void {
    const { campusId, staffId } = this.view.getRawValue();
    if (!campusId || !staffId) {
      this.balance.set([]);
      return;
    }
    this.leave.getBalance(undefined, staffId, campusId, this.balanceYear).subscribe({
      next: (rows) => this.balance.set(rows),
      error: (error: unknown) => this.toast.error(error),
    });
  }

  protected setAllowance(): void {
    const { campusId, staffId } = this.view.getRawValue();
    const person = this.staffList().find((p) => p.id === staffId);
    if (!person) {
      return;
    }
    const data: StaffLeaveAllowanceData = { staffId, staffName: `${person.firstName} ${person.lastName}`, campusId, year: this.balanceYear };
    this.whenSaved(this.dialog.open<StaffLeaveAllowanceDialog, StaffLeaveAllowanceData, boolean>(StaffLeaveAllowanceDialog, { ...FORM_DIALOG, data }), () => this.loadBalance());
  }

  protected campusName(campusId: string): string {
    return this.campusList().find((c) => c.id === campusId)?.name ?? '';
  }

  protected typeLabel(type: LeaveType): string {
    return leaveTypeLabel(type);
  }

  protected statusLabel(status: LeaveStatus): string {
    return leaveStatusLabel(status);
  }

  protected apply(): void {
    const data: StaffLeaveApplyData = { campusId: this.view.controls.campusId.value, staff: this.staffList() };
    this.whenSaved(this.dialog.open<StaffLeaveApplyDialog, StaffLeaveApplyData, boolean>(StaffLeaveApplyDialog, { ...FORM_DIALOG, data }), () => this.load());
  }

  protected trackLabel(value: unknown): string {
    return staffTrackLabel(value);
  }

  /** Opens the detail card of one leave: the day breakdown and the decision and cancellation reasons (EDP-57). */
  protected openDetail(row: LeaveApplicationDto): void {
    this.leave.getLeaveDetail(row.id, undefined).subscribe({
      next: (detail) => this.detail.set(detail),
      error: (error: unknown) => this.toast.error(error),
    });
  }

  protected closeDetail(): void {
    this.detail.set(null);
  }

  /** Approves or rejects a pending leave, or cancels an approved one (EDP-57). */
  protected answer(leave: LeaveApplicationDto, answer: LeaveAnswer): void {
    const data: StaffLeaveAnswerData = { leave, answer };
    this.whenSaved(this.dialog.open<StaffLeaveAnswerDialog, StaffLeaveAnswerData, boolean>(StaffLeaveAnswerDialog, { ...FORM_DIALOG, data }), () => {
      this.detail.set(null);
      this.load();
    });
  }

  private whenSaved(dialog: MatDialogRef<unknown, boolean>, reload: () => void): void {
    dialog.afterClosed().subscribe((saved) => {
      if (saved) {
        reload();
      }
    });
  }
}
