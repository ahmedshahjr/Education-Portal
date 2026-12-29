import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormBuilder, FormGroupDirective, ReactiveFormsModule, ValidatorFn, Validators } from '@angular/forms';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { RightsService } from '../../core/rights/rights.service';
import { staffTrackLabel } from '../hr-shared/hr-labels';
import { fromPickerDate, pickerControl, pickerErrorState, toPickerDate } from '../../shared/date/picker-date';
import { ToastService } from '../../shared/services/toast.service';
import {
  AccessRight,
  CampusDto,
  CampusesClient,
  ModuleCode,
  NonTeachingDepartment,
  RecordStaffAttendanceCommand,
  RecordStaffTimesCommand,
  SaveStaffRegisterCommand,
  StaffRegisterEntry,
  StaffRosterEntryDto,
  SetStaffShiftHoursCommand,
  ShiftRoster,
  StaffShiftHoursDto,
  StaffAttendanceClient,
  StaffAttendanceDto,
  StaffAttendanceStatus,
  StaffTrack,
  UserDetailsClient,
  UserDetailsDto,
} from '../../web-api-client';
import { staffAttendanceLabel } from '../../shared/labels/hr-labels';
import { requestedCampusId } from '../../shared/components/campus-filter/requested-campus';

/** The longest register the server returns, in days (GetStaffAttendanceQueryHandler.MaxRangeDays). */
export const MAX_REGISTER_RANGE_DAYS = 62;

export const ATTENDANCE_STATUSES: readonly StaffAttendanceStatus[] = [
  StaffAttendanceStatus.Present,
  StaffAttendanceStatus.Absent,
  StaffAttendanceStatus.Late,
  StaffAttendanceStatus.HalfDay,
  StaffAttendanceStatus.OnLeave,
];

/** The server's limit (StaffAttendance.RemarksMaxLength), mirrored. */
export const REMARKS_MAX_LENGTH = 200;

/** A changed status needs remarks saying why, as the server requires (EDP-56). */
function remarksForChange(recorded: () => StaffAttendanceStatus | undefined): ValidatorFn {
  return (group) => {
    const { status, remarks } = group.value as { status: StaffAttendanceStatus; remarks: string };
    return status !== recorded() && !remarks?.trim() ? { reasonNeeded: true } : null;
  };
}

/** A time from a time input (HH:mm) in the form the server reads (HH:mm:ss). */
function toTimeText(value: string): string {
  return value.length === 5 ? `${value}:00` : value;
}

/** One day of the month grid; a blank cell has no day (EDP-56). */
export interface MonthCell {
  readonly day: number | null;
  readonly status: StaffAttendanceStatus | null;
}

/** The day of the month a register row falls on. The client gives the date as a string or a Date. */
function dayOf(date: unknown): number {
  const iso = date instanceof Date ? date.toISOString() : String(date);
  return Number(iso.slice(8, 10));
}

/**
 * The generated client types the nullable enum columns of the register as untyped classes, but the values are the enum
 * names as strings, so the filters compare text.
 */
function asText(value: unknown): string | null {
  return typeof value === 'string' ? value : null;
}

/**
 * The staff attendance register of one campus on one day (HR & Payroll, EDP-56): the marks already recorded, and a form to
 * record one staff member's mark. The server decides what the user may change; the form only follows the user's rights.
 */
@Component({
  selector: 'app-staff-attendance-page',
  imports: [MatTableModule, CalendarDatePipe, ReactiveFormsModule, MatButtonModule, MatCardModule, MatDatepickerModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  providers: [provideNativeDateAdapter()],
  templateUrl: './staff-attendance.page.html',
  styleUrl: './staff-attendance.page.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StaffAttendancePage {
  private readonly attendance = inject(StaffAttendanceClient);
  private readonly campuses = inject(CampusesClient);
  private readonly people = inject(UserDetailsClient);
  private readonly rights = inject(RightsService);
  private readonly toast = inject(ToastService);
  private readonly fb = inject(FormBuilder);

  protected readonly statuses = ATTENDANCE_STATUSES;
  protected readonly campusList = signal<readonly CampusDto[]>([]);
  private readonly linkedCampusId = requestedCampusId();
  protected readonly staffList = signal<readonly UserDetailsDto[]>([]);
  protected readonly register = signal<readonly StaffAttendanceDto[]>([]);
  protected readonly busy = signal(false);
  /** True when the Date and To dates do not form a range the server accepts (EDP-56). */
  protected readonly rangeError = signal(false);
  protected readonly canRecord = computed(() => this.rights.can(ModuleCode.HrPayroll, AccessRight.Create));
  /** Correcting a recorded mark needs the Edit right, not Create (EDP-56). */
  protected readonly canCorrect = computed(() => this.rights.can(ModuleCode.HrPayroll, AccessRight.Edit));
  /** The recorded mark being corrected, or null. The correction form never offers a new mark. */
  protected readonly correction = signal<StaffAttendanceDto | null>(null);
  protected readonly correctForm = this.fb.nonNullable.group(
    {
      status: [StaffAttendanceStatus.Present, [Validators.required]],
      remarks: ['', [Validators.maxLength(REMARKS_MAX_LENGTH)]],
    },
    { validators: remarksForChange(() => this.correction()?.status) },
  );

  /** The staff of the campus not yet marked on the Date, and the status chosen for each (EDP-56). */
  protected readonly roster = signal<readonly StaffRosterEntryDto[]>([]);
  protected readonly rosterStatus = signal<Readonly<Record<string, StaffAttendanceStatus>>>({});

  /** The status the register is filtered to, or null for every status (EDP-56). */
  protected readonly statusFilter = signal<StaffAttendanceStatus | null>(null);

  /** The shift hours the school entered for the campus (EDP-56). Empty until the school sets some. */
  protected readonly shiftHours = signal<readonly StaffShiftHoursDto[]>([]);
  protected readonly shifts: readonly ShiftRoster[] = Object.values(ShiftRoster);
  protected readonly shiftForm = this.fb.nonNullable.group({
    shift: [ShiftRoster.Morning as ShiftRoster, [Validators.required]],
    start: ['08:00', [Validators.required]],
    end: ['13:00', [Validators.required]],
  });
  protected readonly timesForm = this.fb.nonNullable.group({
    staffId: ['', [Validators.required]],
    checkIn: [''],
    checkOut: [''],
  });

  /** The track and department the register is filtered to, or null for every one (EDP-56). */
  protected readonly trackFilter = signal<string | null>(null);
  protected readonly departmentFilter = signal<string | null>(null);
  protected readonly tracks: readonly string[] = Object.values(StaffTrack);
  protected readonly departments: readonly string[] = Object.values(NonTeachingDepartment);

  /** The register after the status, track and department filters. */
  protected readonly visibleRegister = computed(() =>
    this.register().filter(
      (row) =>
        (this.statusFilter() === null || row.status === this.statusFilter()) &&
        (this.trackFilter() === null || asText(row.track) === this.trackFilter()) &&
        (this.departmentFilter() === null || asText(row.department) === this.departmentFilter())
    )
  );

  /** The staff member whose month is shown below the register, and that month's marks (EDP-56). */
  protected readonly monthStaffName = signal<string | null>(null);
  protected readonly monthRows = signal<readonly StaffAttendanceDto[]>([]);

  /** The month shown below the register as yyyy-mm, for the calendar grid (EDP-56). */
  protected readonly monthKey = signal<string | null>(null);

  /** One cell per day of the shown month, after the blanks that line the first day up with its weekday (EDP-56). */
  protected readonly monthGrid = computed<readonly MonthCell[]>(() => {
    const key = this.monthKey();
    if (key === null) {
      return [];
    }
    const [year, month] = key.split('-').map(Number);
    const days = new Date(Date.UTC(year, month, 0)).getUTCDate();
    const firstWeekday = new Date(Date.UTC(year, month - 1, 1)).getUTCDay();
    const byDay = new Map(this.monthRows().map((row) => [dayOf(row.date), row.status]));
    const blanks: MonthCell[] = Array.from({ length: firstWeekday }, () => ({ day: null, status: null }));
    const cells: MonthCell[] = Array.from({ length: days }, (_, index) => ({ day: index + 1, status: byDay.get(index + 1) ?? null }));
    return [...blanks, ...cells];
  });

  /** How many days of the shown month have each status. */
  protected readonly monthTotals = computed(() =>
    ATTENDANCE_STATUSES.map((status) => ({ status, count: this.monthRows().filter((row) => row.status === status).length }))
  );

  protected readonly toPickerDate = toPickerDate;
  protected readonly fromPickerDate = fromPickerDate;
  protected readonly pickerErrorState = pickerErrorState;
  protected readonly pickerControl = pickerControl;
  protected readonly view = this.fb.nonNullable.group({
    /** An empty campus is every campus the user can see (EDP-56). Recording and shift hours need one campus. */
    campusId: [''],
    date: [new Date().toISOString().slice(0, 10), [Validators.required]],
    to: [new Date().toISOString().slice(0, 10), [Validators.required]],
  });

  protected readonly form = this.fb.nonNullable.group({
    staffId: ['', [Validators.required]],
    status: [StaffAttendanceStatus.Present, [Validators.required]],
    remarks: ['', [Validators.maxLength(REMARKS_MAX_LENGTH)]],
  });

  constructor() {
    this.campuses.getCampuses().subscribe({
      next: (list) => {
        this.campusList.set(list);
        this.campusesLoaded = true;
        if (list.length > 0 && !this.view.controls.campusId.value) {
          this.view.controls.campusId.setValue((list.find((c) => c.id === this.linkedCampusId) ?? list[0]).id);
        } else {
          this.load();
        }
      },
      error: (error: unknown) => this.toast.error(error),
    });
    this.people.getUserDetails(undefined).subscribe({
      next: (list) => this.staffList.set(list),
      error: (error: unknown) => this.toast.error(error),
    });
    this.view.valueChanges.subscribe(() => this.load());
    this.load();
  }

  /** False until the campuses have loaded, so the first register request names the campus (EDP-56). */
  private campusesLoaded = false;

  /** Loads the register from the Date to the To date (EDP-56). Recording uses the Date only. */
  protected load(): void {
    const { campusId, date, to } = this.view.getRawValue();
    if (!this.campusesLoaded || !date || !to) {
      this.register.set([]);
      this.roster.set([]);
      this.rangeError.set(false);
      return;
    }
    if (!this.isValidRange(date, to)) {
      this.register.set([]);
      this.rangeError.set(true);
      return;
    }
    this.rangeError.set(false);
    this.loadShiftHours();
    this.loadRoster();
    this.attendance.getRegister(undefined, campusId || undefined, new Date(date), new Date(to), null, null).subscribe({
      next: (rows) => this.register.set(rows),
      error: (error: unknown) => this.toast.error(error),
    });
  }

  /** Loads the staff still to be marked on the Date; recording needs one campus and the Create right. */
  private loadRoster(): void {
    const { campusId, date } = this.view.getRawValue();
    if (!campusId || !this.canRecord()) {
      this.roster.set([]);
      return;
    }
    this.attendance.getUnmarkedStaff(undefined, campusId, new Date(date)).subscribe({
      next: (list) => {
        this.roster.set(list);
        this.rosterStatus.set(Object.fromEntries(list.map((p) => [p.staffId, p.onLeave ? StaffAttendanceStatus.OnLeave : StaffAttendanceStatus.Present])));
      },
      error: (error: unknown) => this.toast.error(error),
    });
  }

  protected setRosterStatus(staffId: string, status: StaffAttendanceStatus): void {
    this.rosterStatus.update((current) => ({ ...current, [staffId]: status }));
  }

  /** Saves every listed person's status for the Date in one request (EDP-56). */
  protected saveRegister(): void {
    const { campusId, date } = this.view.getRawValue();
    if (!campusId || !date || this.roster().length === 0 || this.busy()) {
      return;
    }
    const entries = this.roster().map((p) => new StaffRegisterEntry({ staffId: p.staffId, status: this.rosterStatus()[p.staffId] }));
    this.busy.set(true);
    this.attendance.saveDayRegister(undefined, new SaveStaffRegisterCommand({ campusId, date: new Date(date), entries })).subscribe({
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

  /** Loads the shift hours of the chosen campus (EDP-56). */
  protected loadShiftHours(): void {
    const { campusId } = this.view.getRawValue();
    if (!campusId) {
      this.shiftHours.set([]);
      return;
    }
    this.attendance.getShiftHours(undefined, campusId).subscribe({
      next: (list) => this.shiftHours.set(list),
      error: (error: unknown) => this.toast.error(error),
    });
  }

  /** Sets the hours of a shift on the chosen campus. The end cannot equal the start (the server's rule, mirrored). */
  protected setShiftHours(): void {
    const { campusId } = this.view.getRawValue();
    const { shift, start, end } = this.shiftForm.getRawValue();
    if (!campusId || this.shiftForm.invalid) {
      return;
    }
    if (start === end) {
      this.shiftForm.controls.end.setErrors({ sameTime: true });
      return;
    }
    this.attendance.setShiftHours(undefined, new SetStaffShiftHoursCommand({ campusId, shift, startTime: toTimeText(start), endTime: toTimeText(end) })).subscribe({
      next: () => this.loadShiftHours(),
      error: (error: unknown) => this.toast.error(error),
    });
  }

  /** Records the check-in and check-out times of the chosen staff member on the Date. A check-out cannot be before the check-in. */
  protected recordTimes(): void {
    const { campusId, date } = this.view.getRawValue();
    const { staffId, checkIn, checkOut } = this.timesForm.getRawValue();
    if (!campusId || !date || !staffId || (!checkIn && !checkOut)) {
      return;
    }
    if (checkIn && checkOut && checkOut < checkIn) {
      this.timesForm.controls.checkOut.setErrors({ beforeCheckIn: true });
      return;
    }
    this.attendance.recordTimes(
      undefined,
      new RecordStaffTimesCommand({
        staffId,
        campusId,
        date: new Date(date),
        checkInTime: checkIn ? toTimeText(checkIn) : undefined,
        checkOutTime: checkOut ? toTimeText(checkOut) : undefined,
      })
    ).subscribe({
      next: () => {
        this.timesForm.patchValue({ checkIn: '', checkOut: '' });
        this.load();
      },
      error: (error: unknown) => this.toast.error(error),
    });
  }

  /** The rule the server applies: To is not before Date, and the range is at most 62 days. */
  private isValidRange(from: string, to: string): boolean {
    const days = (Date.parse(to) - Date.parse(from)) / 86_400_000;
    return days >= 0 && days <= MAX_REGISTER_RANGE_DAYS;
  }

  /** Shows one staff member's marks for the whole month of the chosen date (EDP-56 monthly view). */
  protected viewMonth(row: StaffAttendanceDto): void {
    const { campusId, date } = this.view.getRawValue();
    if (!date) {
      return;
    }
    const [year, month] = date.split('-').map(Number);
    const first = new Date(`${year}-${String(month).padStart(2, '0')}-01`);
    const last = new Date(Date.UTC(year, month, 0));
    this.monthStaffName.set(row.staffName);
    this.monthKey.set(date.slice(0, 7));
    this.attendance.getRegister(undefined, campusId || undefined, first, last, null, null).subscribe({
      next: (rows) => this.monthRows.set(rows.filter((mark) => mark.staffId === row.staffId)),
      error: (error: unknown) => this.toast.error(error),
    });
  }

  protected statusLabel(status: StaffAttendanceStatus): string {
    return staffAttendanceLabel(status);
  }

  /** The translated name of a track (shared with the leave page). */
  protected trackLabel(value: unknown): string {
    return staffTrackLabel(value);
  }

  /** The translated name of a non-teaching department. */
  protected departmentLabel(value: unknown): string {
    const department = asText(value);
    switch (department) {
      case NonTeachingDepartment.Admin:
        return $localize`:@@staffAttendance.dept.admin:Administration`;
      case NonTeachingDepartment.Accounts:
        return $localize`:@@staffAttendance.dept.accounts:Accounts`;
      case NonTeachingDepartment.FrontDesk:
        return $localize`:@@staffAttendance.dept.frontDesk:Front desk`;
      case NonTeachingDepartment.Library:
        return $localize`:@@staffAttendance.dept.library:Library`;
      case NonTeachingDepartment.Lab:
        return $localize`:@@staffAttendance.dept.lab:Laboratory`;
      case NonTeachingDepartment.It:
        return $localize`:@@staffAttendance.dept.it:IT`;
      case NonTeachingDepartment.Transport:
        return $localize`:@@staffAttendance.dept.transport:Transport`;
      case NonTeachingDepartment.Hostel:
        return $localize`:@@staffAttendance.dept.hostel:Hostel`;
      case NonTeachingDepartment.Security:
        return $localize`:@@staffAttendance.dept.security:Security`;
      case NonTeachingDepartment.Maintenance:
        return $localize`:@@staffAttendance.dept.maintenance:Maintenance`;
      default:
        return department ?? '';
    }
  }

  /** A check-in or check-out time as HH:mm; the API sends HH:mm:ss, and a missing time shows as blank. */
  protected clockLabel(value: string | null | undefined): string {
    return value ? value.slice(0, 5) : '';
  }

  /** The translated name of a shift roster. */
  protected shiftLabel(value: unknown): string {
    const shift = asText(value);
    switch (shift) {
      case ShiftRoster.Morning:
        return $localize`:@@staffAttendance.shiftName.morning:Morning`;
      case ShiftRoster.Afternoon:
        return $localize`:@@staffAttendance.shiftName.afternoon:Afternoon`;
      case ShiftRoster.Night:
        return $localize`:@@staffAttendance.shiftName.night:Night`;
      case ShiftRoster.Rotating:
        return $localize`:@@staffAttendance.shiftName.rotating:Rotating`;
      default:
        return shift ?? '';
    }
  }

  protected startCorrection(row: StaffAttendanceDto): void {
    this.correction.set(row);
    this.correctForm.reset({ status: row.status, remarks: row.remarks ?? '' });
  }

  protected cancelCorrection(): void {
    this.correction.set(null);
  }

  protected saveCorrection(): void {
    const mark = this.correction();
    if (!mark || this.correctForm.invalid || this.busy()) {
      this.correctForm.markAllAsTouched();
      return;
    }
    const value = this.correctForm.getRawValue();
    this.busy.set(true);
    this.attendance
      .recordAttendance(undefined, new RecordStaffAttendanceCommand({
        staffId: mark.staffId,
        campusId: mark.campusId,
        date: new Date(mark.date),
        status: value.status,
        remarks: value.remarks.trim() || undefined,
      }))
      .subscribe({
        next: () => {
          this.busy.set(false);
          this.correction.set(null);
          this.load();
        },
        error: (error: unknown) => {
          this.busy.set(false);
          this.toast.error(error);
        },
      });
  }

  protected record(directive: FormGroupDirective): void {
    if (this.form.invalid || this.view.invalid || this.busy()) {
      this.form.markAllAsTouched();
      return;
    }
    const { campusId, date } = this.view.getRawValue();
    if (!campusId) {
      return;
    }
    const value = this.form.getRawValue();
    this.busy.set(true);
    this.attendance
      .recordAttendance(undefined, new RecordStaffAttendanceCommand({
        staffId: value.staffId,
        campusId,
        date: new Date(date),
        status: value.status,
        remarks: value.remarks.trim() || undefined,
      }))
      .subscribe({
        next: () => {
          this.busy.set(false);
          // resetForm also clears the submitted state, so the emptied field is not shown as an error.
          directive.resetForm({ staffId: '', status: StaffAttendanceStatus.Present, remarks: '' });
          this.load();
        },
        error: (error: unknown) => {
          this.busy.set(false);
          this.toast.error(error);
        },
      });
  }
}
