import { ChangeDetectionStrategy, Component, computed, inject, signal, TemplateRef, viewChild } from '@angular/core';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { LocalDatePipe } from '../../core/i18n/local-date.pipe';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { fromPickerDate, pickerControl, pickerErrorState, toPickerDate } from '../../shared/date/picker-date';
import { RightsService } from '../../core/rights/rights.service';
import { staffTrackLabel } from '../hr-shared/hr-labels';
import { ToastService } from '../../shared/services/toast.service';
import {
  AccessRight,
  ApplyLeaveCommand,
  CampusDto,
  CampusesClient,
  CancelLeaveCommand,
  DecideLeaveCommand,
  LeaveApplicationDetailDto,
  LeaveApplicationDto,
  LeaveBalanceDto,
  LeaveClient,
  LeaveStatus,
  LeaveType,
  ModuleCode,
  SetLeaveAllowanceCommand,
  UserDetailsClient,
  UserDetailsDto,
} from '../../web-api-client';
import { leaveStatusLabel, leaveTypeLabel } from '../../shared/labels/hr-labels';
import { requestedCampusId } from '../../shared/components/campus-filter/requested-campus';
import { LeaveBalanceTableComponent } from './leave-balance-table.component';

export const LEAVE_TYPES: readonly LeaveType[] = [
  LeaveType.Annual,
  LeaveType.Sick,
  LeaveType.Casual,
  LeaveType.Parental,
  LeaveType.Unpaid,
];

/** The reason and the decision remarks are both capped at 500 characters on the server (EDP-57). */
const TEXT_MAX_LENGTH = 500;

/** A leave allowance is 0 to 366 days a year on the server (EDP-63). */
const ALLOWANCE_MAX_DAYS = 366;

/**
 * The last day must not be before the first day (the server's DateRangeInvalid). Both are `yyyy-mm-dd` strings from native
 * date inputs, which sort in date order, so they compare as text. A blank date is left to `required`.
 */
function endsOnOrAfterStart(group: AbstractControl): ValidationErrors | null {
  const start = group.get('startDate')?.value as string | undefined;
  const end = group.get('endDate')?.value as string | undefined;
  return start && end && end < start ? { endsBeforeStart: true } : null;
}

/**
 * Staff leave of one campus (HR & Payroll, EDP-57): the applications on the campus, a form to apply for leave (Create right),
 * and approve or reject buttons for pending applications (Approve right). The server decides what the user may do; the page
 * only follows the user's rights and mirrors the server's checks so a wrong value is shown before a request is sent.
 */
@Component({
  selector: 'app-staff-leave-page',
  imports: [DataTableComponent, LeaveBalanceTableComponent, CalendarDatePipe, LocalDatePipe, ReactiveFormsModule, MatButtonModule, MatCardModule, MatDatepickerModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  providers: [provideNativeDateAdapter()],
  templateUrl: './staff-leave.page.html',
  styleUrl: './staff-leave.page.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StaffLeavePage {
  private readonly leave = inject(LeaveClient);
  private readonly campuses = inject(CampusesClient);
  private readonly people = inject(UserDetailsClient);
  private readonly rights = inject(RightsService);
  private readonly toast = inject(ToastService);
  private readonly fb = inject(FormBuilder);

  protected readonly types = LEAVE_TYPES;
  protected readonly maxLength = TEXT_MAX_LENGTH;
  protected readonly decidedByNoStaffRecord = $localize`:@@staffLeave.detail.noStaffRecord:Account without a staff record`;
  protected readonly campusList = signal<readonly CampusDto[]>([]);
  private readonly linkedCampusId = requestedCampusId();
  protected readonly staffList = signal<readonly UserDetailsDto[]>([]);
  protected readonly applications = signal<readonly LeaveApplicationDto[]>([]);
  protected readonly busy = signal(false);
  protected readonly canApply = computed(() => this.rights.can(ModuleCode.HrPayroll, AccessRight.Create));
  protected readonly canDecide = computed(() => this.rights.can(ModuleCode.HrPayroll, AccessRight.Approve));
  protected readonly canSetAllowance = computed(() => this.rights.can(ModuleCode.HrPayroll, AccessRight.Edit));
  protected readonly balance = signal<readonly LeaveBalanceDto[]>([]);
  protected readonly balanceYear = new Date().getFullYear();

  readonly view = this.fb.nonNullable.group({
    campusId: ['', [Validators.required]],
    staffId: [''],
  });

  readonly allowanceForm = this.fb.nonNullable.group({
    type: [LeaveType.Annual, [Validators.required]],
    days: [0, [Validators.required, Validators.min(0), Validators.max(ALLOWANCE_MAX_DAYS)]],
  });

  protected readonly toPickerDate = toPickerDate;
  protected readonly fromPickerDate = fromPickerDate;
  protected readonly pickerErrorState = pickerErrorState;
  protected readonly pickerControl = pickerControl;
  protected readonly form = this.fb.nonNullable.group(
    {
      staffId: ['', [Validators.required]],
      type: [LeaveType.Annual, [Validators.required]],
      startDate: [new Date().toISOString().slice(0, 10), [Validators.required]],
      endDate: [new Date().toISOString().slice(0, 10), [Validators.required]],
      reason: ['', [Validators.required, Validators.maxLength(TEXT_MAX_LENGTH)]],
    },
    { validators: [endsOnOrAfterStart] },
  );

  protected readonly remarks = this.fb.nonNullable.control('', [Validators.maxLength(TEXT_MAX_LENGTH)]);
  /** The dates the list covers: an empty value is every date (EDP-57). Status, type and track are filtered on the column headers. */
  protected readonly filters = this.fb.nonNullable.group({ from: [''], to: [''] });
  /** The leave shown in the detail card, or null. */
  protected readonly detail = signal<LeaveApplicationDetailDto | null>(null);
  protected readonly cancelReason = this.fb.nonNullable.control('', [
    Validators.required,
    Validators.pattern(/\S/),
    Validators.maxLength(TEXT_MAX_LENGTH),
  ]);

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
      return;
    }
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
        next: (rows) => this.applications.set(rows),
        error: (error: unknown) => this.toast.error(error),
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
    if (this.allowanceForm.invalid || !campusId || !staffId || this.busy()) {
      this.allowanceForm.markAllAsTouched();
      return;
    }
    const value = this.allowanceForm.getRawValue();
    this.busy.set(true);
    this.leave
      .setLeaveAllowance(undefined, new SetLeaveAllowanceCommand({ staffId, campusId, type: value.type, year: this.balanceYear, days: value.days }))
      .subscribe({
        next: () => {
          this.busy.set(false);
          this.loadBalance();
        },
        error: (error: unknown) => {
          this.busy.set(false);
          this.toast.error(error);
        },
      });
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
    if (this.form.invalid || this.view.invalid || this.busy()) {
      this.form.markAllAsTouched();
      return;
    }
    const { campusId } = this.view.getRawValue();
    const value = this.form.getRawValue();
    this.busy.set(true);
    this.leave
      .apply(undefined, new ApplyLeaveCommand({
        staffId: value.staffId,
        campusId,
        type: value.type,
        startDate: new Date(value.startDate),
        endDate: new Date(value.endDate),
        reason: value.reason.trim(),
      }))
      .subscribe({
        next: () => {
          this.busy.set(false);
          this.form.reset({ staffId: '', type: LeaveType.Annual, startDate: new Date().toISOString().slice(0, 10), endDate: new Date().toISOString().slice(0, 10), reason: '' });
          this.load();
        },
        error: (error: unknown) => {
          this.busy.set(false);
          this.toast.error(error);
        },
      });
  }

  protected trackLabel(value: unknown): string {
    return staffTrackLabel(value);
  }

  /** Opens the detail card of one leave: the day breakdown and the decision and cancellation reasons (EDP-57). */
  protected openDetail(row: LeaveApplicationDto): void {
    this.leave.getLeaveDetail(row.id, undefined).subscribe({
      next: (detail) => {
        this.detail.set(detail);
        this.cancelReason.reset('');
      },
      error: (error: unknown) => this.toast.error(error),
    });
  }

  protected closeDetail(): void {
    this.detail.set(null);
  }

  /** Cancels an approved leave with the reason typed, which is required (EDP-57). */
  protected cancel(row: LeaveApplicationDto): void {
    if (this.cancelReason.invalid || this.busy()) {
      this.cancelReason.markAsTouched();
      return;
    }
    this.busy.set(true);
    this.leave
      .cancelLeave(row.id, undefined, new CancelLeaveCommand({ leaveId: row.id, reason: this.cancelReason.value.trim() }))
      .subscribe({
        next: () => {
          this.busy.set(false);
          this.detail.set(null);
          this.load();
        },
        error: (error: unknown) => {
          this.busy.set(false);
          this.toast.error(error);
        },
      });
  }

  protected decide(row: LeaveApplicationDto, approve: boolean): void {
    if (this.remarks.invalid || this.busy()) {
      this.remarks.markAsTouched();
      return;
    }
    this.busy.set(true);
    const remarks = this.remarks.value.trim();
    this.leave
      .decide2(row.id, undefined, new DecideLeaveCommand({ leaveId: row.id, approve, remarks: remarks || undefined }))
      .subscribe({
        next: () => {
          this.busy.set(false);
          this.remarks.reset('');
          this.load();
        },
        error: (error: unknown) => {
          this.busy.set(false);
          this.toast.error(error);
        },
      });
  }
}
