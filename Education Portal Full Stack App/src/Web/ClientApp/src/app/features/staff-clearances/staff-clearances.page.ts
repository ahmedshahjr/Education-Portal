import { ChangeDetectionStrategy, Component, computed, inject, signal, TemplateRef, viewChild } from '@angular/core';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidatorFn, Validators } from '@angular/forms';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { fromPickerDate, pickerControl, pickerErrorState, toPickerDate } from '../../shared/date/picker-date';
import { RightsService } from '../../core/rights/rights.service';
import { ToastService } from '../../shared/services/toast.service';
import {
  AccessRight,
  CampusDto,
  CampusesClient,
  ClearanceStanding,
  ClearanceStatus,
  ClearanceType,
  ModuleCode,
  NonTeachingDepartment,
  RecordStaffClearanceCommand,
  StaffClearanceDto,
  StaffClearanceHistoryDto,
  StaffClearancesClient,
  StaffTrack,
  UpdateStaffClearanceStatusCommand,
  UserDetailsClient,
  UserDetailsDto,
} from '../../web-api-client';
import { LocalDatePipe } from '../../core/i18n/local-date.pipe';
import { BadgeTone, StatusBadgeComponent } from '../../shared/components/status-badge/status-badge.component';
import { clearanceStandingLabel, clearanceTypeLabel, departmentLabel, trackLabel } from '../staff/staff.logic';

export const CLEARANCE_TYPES: readonly ClearanceType[] = [
  ClearanceType.DrivingLicence,
  ClearanceType.PoliceClearance,
  ClearanceType.GoodConductCertificate,
  ClearanceType.TeachingPermit,
  ClearanceType.MedicalFitness,
  ClearanceType.WorkPermit,
];

/** Statuses a user can set. Verifying also needs the Approve right, so the list is built per user. */
const STATUS_CHOICES: readonly ClearanceStatus[] = [ClearanceStatus.Pending, ClearanceStatus.Verified, ClearanceStatus.Failed];

/** The day a date-only value falls on, as yyyy-mm-dd, in UTC (the same day the server compares with). */
const dayKey = (date: Date): string => date.toISOString().slice(0, 10);

/** A verified clearance needs an expiry date after today: the same rule the server applies (the picker shows this error). */
const expiryRequiredValidator: ValidatorFn = (control: AbstractControl) => {
  const status = control.parent?.get('status')?.value;
  const expiry = control.value as string;
  return status === ClearanceStatus.Verified && (!expiry || expiry <= dayKey(new Date())) ? { expiryRequired: true } : null;
};

/**
 * The staff clearances of one campus (HR & Payroll, EDP-53): each licence or certificate with its standing today, a form to
 * record a clearance, and an update of a clearance's status. The server decides what the user may change; the page only
 * follows the user's rights so that it does not offer what the server would refuse.
 */
@Component({
  selector: 'app-staff-clearances-page',
  imports: [DataTableComponent, MatTableModule, ReactiveFormsModule, MatButtonModule, MatCardModule, MatDatepickerModule, MatFormFieldModule, MatInputModule, MatSelectModule, CalendarDatePipe, LocalDatePipe, StatusBadgeComponent],
  providers: [provideNativeDateAdapter()],
  templateUrl: './staff-clearances.page.html',
  styleUrl: './staff-clearances.page.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StaffClearancesPage {
  private readonly clearanceApi = inject(StaffClearancesClient);
  private readonly campuses = inject(CampusesClient);
  private readonly people = inject(UserDetailsClient);
  private readonly rights = inject(RightsService);
  private readonly toast = inject(ToastService);
  private readonly fb = inject(FormBuilder);

  protected readonly removedStaff = $localize`:@@staffClearances.removedStaff:Removed staff member`;
  protected readonly types = CLEARANCE_TYPES;
  protected readonly historyOf = signal<StaffClearanceDto | null>(null);
  protected readonly history = signal<readonly StaffClearanceHistoryDto[]>([]);
  protected readonly campusName = computed(() => new Map(this.campusList().map((c) => [c.id, c.name])));
  protected readonly campusList = signal<readonly CampusDto[]>([]);
  protected readonly staffList = signal<readonly UserDetailsDto[]>([]);
  protected readonly clearances = signal<readonly StaffClearanceDto[]>([]);
  protected readonly selected = signal<StaffClearanceDto | null>(null);
  protected readonly busy = signal(false);
  protected readonly canRecord = computed(() => this.rights.can(ModuleCode.HrPayroll, AccessRight.Create));
  protected readonly canEdit = computed(() => this.rights.can(ModuleCode.HrPayroll, AccessRight.Edit));
  protected readonly canVerify = computed(() => this.canEdit() && this.rights.can(ModuleCode.HrPayroll, AccessRight.Approve));
  protected readonly statusChoices = computed(() =>
    this.rights.can(ModuleCode.HrPayroll, AccessRight.Approve)
      ? STATUS_CHOICES
      : STATUS_CHOICES.filter((status) => status !== ClearanceStatus.Verified),
  );

  protected readonly toPickerDate = toPickerDate;
  protected readonly fromPickerDate = fromPickerDate;
  protected readonly pickerErrorState = pickerErrorState;
  protected readonly pickerControl = pickerControl;
  protected readonly view = this.fb.nonNullable.group({
    campusId: ['', [Validators.required]],
  });

  protected readonly form = this.fb.nonNullable.group({
    staffId: ['', [Validators.required]],
    type: [ClearanceType.DrivingLicence as ClearanceType, [Validators.required]],
  });

  protected readonly update = this.fb.nonNullable.group({
    status: [ClearanceStatus.Pending as ClearanceStatus, [Validators.required]],
    expiry: ['', [expiryRequiredValidator]],
  });

  private readonly staffCell = viewChild.required<TemplateRef<DataTableCellContext<StaffClearanceDto>>>('staffCell');
  private readonly statusCell = viewChild.required<TemplateRef<DataTableCellContext<StaffClearanceDto>>>('statusCell');
  private readonly expiryCell = viewChild.required<TemplateRef<DataTableCellContext<StaffClearanceDto>>>('expiryCell');
  private readonly actionsCell = viewChild.required<TemplateRef<DataTableCellContext<StaffClearanceDto>>>('actionsCell');

  protected readonly columns = computed<DataTableColumn<StaffClearanceDto>[]>(() => [
    { key: 'code', header: $localize`:@@staffClearances.col.code:Employee code`, valueFn: (r) => r.employeeCode },
    { key: 'staff', header: $localize`:@@staffClearances.col.staff:Staff member`, valueFn: (r) => r.staffName || this.removedStaff, cell: this.staffCell() },
    { key: 'campus', header: $localize`:@@staffClearances.col.campus:Campus`, valueFn: (r) => this.campusName().get(r.campusId) ?? '' },
    { key: 'track', filter: true, header: $localize`:@@staffClearances.col.track:Track / Department`, valueFn: (r) => this.trackText(r) },
    { key: 'type', filter: true, header: $localize`:@@staffClearances.col.type:Clearance`, valueFn: (r) => clearanceTypeLabel(r.type) },
    { key: 'status', filter: true, header: $localize`:@@staffClearances.col.status:Status`, valueFn: (r) => clearanceStandingLabel(r.standing), cell: this.statusCell() },
    { key: 'expiry', header: $localize`:@@staffClearances.col.expiry:Expiry`, valueFn: (r) => r.expiryDate?.toISOString() ?? '', cell: this.expiryCell() },
    { key: 'actions', header: $localize`:@@staffClearances.col.actions:Actions`, sortable: false, stickyEnd: true, cell: this.actionsCell() },
  ]);

  constructor() {
    this.campuses.getCampuses().subscribe({
      next: (list) => {
        this.campusList.set(list);
        if (list.length > 0 && !this.view.controls.campusId.value) {
          this.view.controls.campusId.setValue(list[0].id);
        }
      },
      error: (error: unknown) => this.toast.error(error),
    });
    this.people.getUserDetails(undefined).subscribe({
      next: (list) => this.staffList.set(list),
      error: (error: unknown) => this.toast.error(error),
    });
    this.view.valueChanges.subscribe(() => {
      this.historyOf.set(null);
      this.load();
    });
    this.update.controls.status.valueChanges.subscribe(() => this.update.controls.expiry.updateValueAndValidity());
    this.load();
  }

  /** True when a verified clearance has no expiry date after today: the same rule the server applies. */
  protected get expiryMissing(): boolean {
    const { status, expiry } = this.update.getRawValue();
    return status === ClearanceStatus.Verified && (!expiry || expiry <= dayKey(new Date()));
  }

  protected load(): void {
    const { campusId } = this.view.getRawValue();
    if (!campusId) {
      this.clearances.set([]);
      return;
    }
    this.clearanceApi.getClearances(undefined, campusId, undefined, undefined).subscribe({
      next: (rows) => this.clearances.set(rows),
      error: (error: unknown) => this.toast.error(error),
    });
  }

  protected select(row: StaffClearanceDto): void {
    this.selected.set(row);
    this.update.setValue({
      status: row.status,
      expiry: row.expiryDate ? dayKey(row.expiryDate) : '',
    });
  }

  protected verify(row: StaffClearanceDto): void {
    this.select(row);
    this.update.controls.status.setValue(ClearanceStatus.Verified);
  }

  protected showHistory(row: StaffClearanceDto): void {
    this.historyOf.set(row);
    this.history.set([]);
    this.clearanceApi.getClearanceHistory(row.id, undefined).subscribe({
      next: (entries) => this.history.set(entries),
      error: (error: unknown) => this.toast.error(error),
    });
  }

  /** The teaching track, or the non-teaching department; empty for a person without a staff profile. */
  protected trackText(row: StaffClearanceDto): string {
    // NSwag types nullable enums as generated classes; the values on the wire are the enums' names.
    const track = row.track as unknown as StaffTrack | undefined;
    const department = row.department as unknown as NonTeachingDepartment | undefined;
    if (!track) {
      return '';
    }
    return department ? `${trackLabel(track)} / ${departmentLabel(department)}` : trackLabel(track);
  }

  protected standingTone(standing: ClearanceStanding): BadgeTone {
    switch (standing) {
      case ClearanceStanding.Verified:
        return 'success';
      case ClearanceStanding.ExpiringSoon:
        return 'warning';
      case ClearanceStanding.Pending:
        return 'primary';
      default:
        return 'error';
    }
  }

  protected typeLabel(type: ClearanceType): string {
    return clearanceTypeLabel(type);
  }

  protected statusLabel(status: ClearanceStatus): string {
    switch (status) {
      case ClearanceStatus.Pending:
        return $localize`:@@staffClearances.status.pending:Pending`;
      case ClearanceStatus.Verified:
        return $localize`:@@staffClearances.status.verified:Verified`;
      case ClearanceStatus.Failed:
        return $localize`:@@staffClearances.status.failed:Failed`;
    }
  }

  protected standingLabel(standing: ClearanceStanding): string {
    return clearanceStandingLabel(standing);
  }

  protected record(): void {
    if (this.form.invalid || this.view.invalid || this.busy()) {
      this.form.markAllAsTouched();
      return;
    }
    const { campusId } = this.view.getRawValue();
    const value = this.form.getRawValue();
    this.busy.set(true);
    this.clearanceApi
      .recordClearance(undefined, new RecordStaffClearanceCommand({ staffId: value.staffId, campusId, type: value.type }))
      .subscribe({
        next: () => {
          this.busy.set(false);
          this.form.reset({ staffId: '', type: ClearanceType.DrivingLicence });
          this.toast.success($localize`:@@staffClearances.recorded:Clearance recorded.`);
          this.load();
        },
        error: (error: unknown) => {
          this.busy.set(false);
          this.toast.error(error);
        },
      });
  }

  protected save(): void {
    const row = this.selected();
    if (!row || this.update.invalid || this.expiryMissing || this.busy()) {
      this.update.markAllAsTouched();
      return;
    }
    const { status, expiry } = this.update.getRawValue();
    this.busy.set(true);
    this.clearanceApi
      .updateStatus(row.id, undefined, new UpdateStaffClearanceStatusCommand({
        status,
        expiryDate: expiry ? new Date(expiry) : undefined,
      }))
      .subscribe({
        next: () => {
          this.busy.set(false);
          this.selected.set(null);
          this.toast.success($localize`:@@staffClearances.updated:Clearance updated.`);
          this.load();
        },
        error: (error: unknown) => {
          this.busy.set(false);
          this.toast.error(error);
        },
      });
  }
}
