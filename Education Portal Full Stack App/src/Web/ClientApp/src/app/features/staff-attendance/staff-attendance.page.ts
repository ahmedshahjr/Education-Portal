import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog, MatDialogRef } from '@angular/material/dialog';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { CalendarDatePipe, formatCalendarDate } from '../../core/i18n/calendar-date.pipe';
import { LocaleService } from '../../core/i18n/locale.service';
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
  SaveStaffRegisterCommand,
  StaffRegisterEntry,
  StaffRosterEntryDto,
  StaffShiftHoursDto,
  StaffAttendanceClient,
  StaffAttendanceDto,
  StaffAttendanceStatus,
  StaffTrack,
  UserDetailsClient,
  UserDetailsDto,
} from '../../web-api-client';
import { AppIconComponent } from '../../shared/components/app-icon/app-icon.component';
import { FORM_DIALOG } from '../../shared/components/entity-form/form-dialog.component';
import { staffAttendanceLabel } from '../../shared/labels/hr-labels';
import { requestedCampusId } from '../../shared/components/campus-filter/requested-campus';
import { ATTENDANCE_STATUSES, shiftLabel } from './staff-attendance.logic';
import { StaffMarkData, StaffMarkDialog } from './staff-mark.dialog';
import { StaffShiftHoursData, StaffShiftHoursDialog } from './staff-shift-hours.dialog';
import { StaffTimesData, StaffTimesDialog } from './staff-times.dialog';

/** The longest register the server returns, in days (GetStaffAttendanceQueryHandler.MaxRangeDays). */
const MAX_REGISTER_RANGE_DAYS = 62;

/** One day of the month grid; a blank cell has no day (EDP-56). */
interface MonthCell {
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
 * The staff attendance register of one campus on one day (HR & Payroll, EDP-56): the marks already recorded and the
 * register of the staff still to be marked. One mark, a correction, the times and the shift hours open in dialogs. The server
 * decides what the user may change; the page only follows the user's rights.
 */
@Component({
  selector: 'app-staff-attendance-page',
  imports: [AppIconComponent, MatTableModule, CalendarDatePipe, ReactiveFormsModule, MatButtonModule, MatCardModule, MatDatepickerModule, MatFormFieldModule, MatInputModule, MatSelectModule],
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
  private readonly dialog = inject(MatDialog);
  private readonly culture = inject(LocaleService).culture;

  protected readonly statuses = ATTENDANCE_STATUSES;
  protected readonly shiftLabel = shiftLabel;
  protected readonly campusList = signal<readonly CampusDto[]>([]);
  private readonly linkedCampusId = requestedCampusId();
  protected readonly staffList = signal<readonly UserDetailsDto[]>([]);
  protected readonly register = signal<readonly StaffAttendanceDto[]>([]);
  protected readonly busy = signal(false);
  /** True when the Date and To dates do not form a range the server accepts (EDP-56). */
  protected readonly rangeError = signal(false);
  protected readonly canRecord = computed(() => this.rights.can(ModuleCode.HrPayroll, AccessRight.Create));
  /** Correcting a recorded mark and setting the shift hours need the Edit right, not Create (EDP-56). */
  protected readonly canCorrect = computed(() => this.rights.can(ModuleCode.HrPayroll, AccessRight.Edit));
  /** The staff of the campus not yet marked on the Date, and the status chosen for each (EDP-56). */
  protected readonly roster = signal<readonly StaffRosterEntryDto[]>([]);
  protected readonly rosterStatus = signal<Readonly<Record<string, StaffAttendanceStatus>>>({});

  /** The status the register is filtered to, or null for every status (EDP-56). */
  protected readonly statusFilter = signal<StaffAttendanceStatus | null>(null);

  /** The shift hours the school entered for the campus (EDP-56). Empty until the school sets some. */
  protected readonly shiftHours = signal<readonly StaffShiftHoursDto[]>([]);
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

  /** Sets the hours of a shift on the chosen campus. */
  protected setShiftHours(): void {
    const data: StaffShiftHoursData = { campusId: this.view.controls.campusId.value, hours: this.shiftHours() };
    this.whenSaved(this.dialog.open<StaffShiftHoursDialog, StaffShiftHoursData, boolean>(StaffShiftHoursDialog, { ...FORM_DIALOG, data }), () => this.loadShiftHours());
  }

  /** Records the check-in and check-out times of one staff member on the Date. */
  protected recordTimes(): void {
    const { campusId, date } = this.view.getRawValue();
    const data: StaffTimesData = { campusId, date, staff: this.staffList() };
    this.whenSaved(this.dialog.open<StaffTimesDialog, StaffTimesData, boolean>(StaffTimesDialog, { ...FORM_DIALOG, data }), () => this.load());
  }

  /** Records one staff member's mark on the Date. */
  protected record(): void {
    const { campusId, date } = this.view.getRawValue();
    this.openMark({ campusId, date: new Date(date), staff: this.staffList() });
  }

  protected correct(mark: StaffAttendanceDto): void {
    this.openMark({ campusId: mark.campusId, date: mark.date, staff: [], mark });
  }

  protected correctLabel(row: StaffAttendanceDto): string {
    const day = formatCalendarDate(row.date, this.culture);
    return $localize`:@@staffAttendance.action.correctLabel:Correct the mark of ${row.staffName}:name:, ${day}:day:`;
  }

  private openMark(data: StaffMarkData): void {
    this.whenSaved(this.dialog.open<StaffMarkDialog, StaffMarkData, boolean>(StaffMarkDialog, { ...FORM_DIALOG, data }), () => this.load());
  }

  private whenSaved(dialog: MatDialogRef<unknown, boolean>, reload: () => void): void {
    dialog.afterClosed().subscribe((saved) => {
      if (saved) {
        reload();
      }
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
}
