import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal, TemplateRef, ViewChild } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatCardModule } from '@angular/material/card';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { problemMessages } from '../../core/http/problem-details';
import { MODULE_CODES } from '../../core/modules/modules.service';
import { RightsService } from '../../core/rights/rights.service';
import { CampusFilterComponent, CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { loadCampusOptions } from '../../shared/components/campus-filter/load-campus-options';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { ToastService } from '../../shared/services/toast.service';
import { AccessRight, AttendanceCorrectionDto, AttendanceLockChangeDto, AttendanceRegisterSummaryDto, AttendanceStatus, CampusesClient, DailyRegisterDto, SectionListItemDto, SectionsClient, UnmarkedSectionDto, UserDetailsClient } from '../../web-api-client';
import { dateKey, fromApiDate } from '../academic-calendar/academic-calendar.logic';
import { fromPickerDate, pickerControl, pickerErrorState, toPickerDate } from '../../shared/date/picker-date';
import { AcademicsLookups } from '../academics/academics-lookups.service';
import { AttendanceMarkRequest, AttendanceRegisterApi } from './attendance-register.api';
import { AttendanceAuditDialogComponent } from './attendance-audit-dialog.component';
import { MyTeachingDayApi } from '../my-teaching-day/my-teaching-day.api';

/** A section choice in the register picker. */
interface PickerSection {
  readonly sectionId: string;
  readonly name: string;
}
import {
  ATTENDANCE_STATUSES,
  attendanceStatusLabel,
  countStatuses,
  notInFutureValidator,
  AttendanceCorrectionReasonMaxLength,
  REMARKS_MAX_LENGTH,
  todayKey,
} from './attendance-register.logic';
import { requestedCampusId } from '../../shared/components/campus-filter/requested-campus';
import { trackByStudent } from '../../shared/models/track-by-student';

/** A student's row in the roll: the saved or default status, and the remarks typed so far. */
interface RollRow {
  readonly studentId: string;
  readonly name: string;
  /** True when an approved leave covers the day, so the teacher sees why the student may be away. */
  readonly onApprovedLeave: boolean;
  /** The student's roll number in this class, or null when none is given. */
  readonly rollNumber: string | null;
  /** The status as saved (or Present when unsaved); a different status is a correction that needs a reason (EDP-34). */
  readonly savedStatus: AttendanceStatus;
  status: AttendanceStatus;
  remarks: string;
}

/**
 * The daily attendance register (EDP-33): a teacher opens a section's roll for a day, every student is Present by default,
 * the exceptions are changed and the register is saved. A date in the future and a closed period are refused, here as on the
 * server, and the saved registers of the section are listed below.
 */
/** A row that can be opened: a saved register (with its day) or a section not yet marked (on the form's day). */
type OpenableRow = { readonly sectionId: string; readonly sectionName?: string; readonly date?: Date };

@Component({
  selector: 'app-attendance-register-page',
  imports: [
    MatTableModule,
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatDatepickerModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    CampusFilterComponent,
    DataTableComponent,
    PageHeaderComponent,
  ],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './attendance-register.page.html',
  styleUrl: '../academics/academics.css',
})
export class AttendanceRegisterPage implements OnInit {
  protected readonly trackByStudent = trackByStudent;
  private readonly api = inject(AttendanceRegisterApi);
  private readonly dialog = inject(MatDialog);
  private readonly campusesClient = inject(CampusesClient);
  private readonly peopleClient = inject(UserDetailsClient);
  private readonly sectionsClient = inject(SectionsClient);
  private readonly toast = inject(ToastService);
  private readonly route = inject(ActivatedRoute);
  private readonly teachingDay = inject(MyTeachingDayApi);
  private readonly rights = inject(RightsService);

  protected readonly statuses = ATTENDANCE_STATUSES;
  protected readonly statusLabel = attendanceStatusLabel;
  protected readonly remarksMax = REMARKS_MAX_LENGTH;
  protected readonly correctionMax = AttendanceCorrectionReasonMaxLength;
  protected readonly today = todayKey();
  protected readonly maxDate = toPickerDate(this.today);
  protected readonly toPickerDate = toPickerDate;
  protected readonly fromPickerDate = fromPickerDate;
  protected readonly pickerErrorState = pickerErrorState;
  protected readonly pickerControl = pickerControl;

  protected readonly form = inject(FormBuilder).group({
    sectionId: ['', Validators.required],
    date: [this.today, [Validators.required, notInFutureValidator]],
  });

  /** The sections the signed-in user may take a register for (EDP-33). */
  protected readonly sections = signal<readonly SectionListItemDto[]>([]);
  /** The signed-in teacher's own sections, listed when the register is opened from My Teaching Day (EDP-63). */
  private readonly ownSections = signal<readonly PickerSection[]>([]);
  private mineOnly = false;
  /** The section choices in the picker: every section, or only the teacher's own when opened from My Teaching Day. */
  protected readonly pickerSections = computed<readonly PickerSection[]>(() =>
    this.mineOnly ? this.ownSections() : this.sections().map((section) => ({ sectionId: section.sectionId, name: section.name })),
  );

  /** The register opened, or null before one is opened. */
  protected readonly register = signal<DailyRegisterDto | null>(null);
  protected readonly rows = signal<readonly RollRow[]>([]);
  protected readonly history = signal<readonly AttendanceRegisterSummaryDto[] | null>(null);
  protected readonly corrections = signal<readonly AttendanceCorrectionDto[] | null>(null);
  /** The lock and unlock history of the section, with the unlock reasons (EDP-34). */
  protected readonly lockHistory = signal<readonly AttendanceLockChangeDto[] | null>(null);
  /** The start and end of the correction log's date range; empty means no limit (EDP-34). */
  protected readonly correctionFrom = signal<string | null>(null);
  protected readonly correctionTo = signal<string | null>(null);

  /** The reason typed for the corrections of a saved register (EDP-34). */
  protected readonly correctionReason = signal('');

  /** The reason typed to unlock a locked register; kept in the lock history (EDP-34). */
  protected readonly unlockReason = signal('');
  protected readonly loadError = signal<string | null>(null);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly busy = signal(false);

  /** The students of the open roll, for the student filter of the correction log (EDP-34). */
  protected readonly studentOptions = computed(() => this.rows().map((row) => ({ id: row.studentId, name: row.name })));

  protected readonly counts = computed(() => countStatuses(this.rows().map((row) => row.status)));
  protected readonly locked = computed(() => this.register()?.locked === true);
  /** Locking and unlocking need the Approve right; the server checks it again (EDP-34). */
  protected readonly canLock = computed(() => this.rights.can(MODULE_CODES.attendance, AccessRight.Approve));
  /** True while a principal has locked the saved register (EDP-34). */
  protected readonly registerLocked = computed(() => this.register()?.registerLocked === true);
  /** A saved register with a status changed needs a reason before it is saved (EDP-34). */
  protected readonly needsReason = computed(() => this.register()?.saved === true && this.rows().some((r) => r.status !== r.savedStatus));
  protected readonly canSave = computed(
    () =>
      this.register() !== null &&
      !this.locked() &&
      !this.registerLocked() &&
      !this.busy() &&
      this.rows().length > 0 &&
      (!this.needsReason() || this.correctionReason().trim() !== '')
  );

  protected readonly correctionColumns: DataTableColumn<AttendanceCorrectionDto>[] = [
    { key: 'changedAt', header: $localize`:@@attendance.colChangedAt:Changed at`, valueFn: (c) => new Date(c.changedAt).toLocaleString() },
    { key: 'campus', header: $localize`:@@attendance.colCampus:Campus`, valueFn: (c) => c.campusName },
    { key: 'section', header: $localize`:@@attendance.colSection:Section`, valueFn: (c) => c.sectionName },
    { key: 'date', header: $localize`:@@attendance.colDate:Date`, valueFn: (c) => dateKey(fromApiDate(c.date)) },
    { key: 'student', header: $localize`:@@attendance.colStudent:Student`, valueFn: (c) => c.studentName },
    { key: 'change', header: $localize`:@@attendance.colChange:Change`, valueFn: (c) => `${attendanceStatusLabel(c.oldStatus)} → ${attendanceStatusLabel(c.newStatus)}` },
    { key: 'reason', header: $localize`:@@attendance.colReason:Reason`, valueFn: (c) => c.reason },
    { key: 'by', header: $localize`:@@attendance.colChangedBy:Changed by`, valueFn: (c) => c.changedBy ?? $localize`:@@attendance.changedByAdministrator:School administrator` },
  ];

  protected readonly lockColumns: DataTableColumn<AttendanceLockChangeDto>[] = [
    { key: 'changedAt', header: $localize`:@@attendance.colChangedAt:Changed at`, valueFn: (c) => new Date(c.changedAt).toLocaleString() },
    { key: 'date', header: $localize`:@@attendance.colDate:Date`, valueFn: (c) => dateKey(fromApiDate(c.date)) },
    { key: 'state', header: $localize`:@@attendance.colLockState:State`, valueFn: (c) => (c.locked ? $localize`:@@attendance.stateLocked:Locked` : $localize`:@@attendance.stateUnlocked:Unlocked`) },
    { key: 'reason', header: $localize`:@@attendance.colReason:Reason`, valueFn: (c) => c.reason ?? '' },
    { key: 'by', header: $localize`:@@attendance.colChangedBy:Changed by`, valueFn: (c) => c.changedBy ?? $localize`:@@attendance.changedByAdministrator:School administrator` },
  ];

  /** The lock filter of the saved registers: null shows both, true only locked, false only open. */
  protected readonly historyLocked = signal<boolean | null>(null);

  /** The date range of the saved registers: from and to, as the register dates. */
  protected readonly historyFrom = signal<string | null>(null);
  protected readonly historyTo = signal<string | null>(null);

  protected setHistoryDate(end: 'from' | 'to', value: string): void {
    if (end === 'from') this.historyFrom.set(value || null);
    else this.historyTo.set(value || null);
    this.loadHistory();
  }

  protected setHistoryLocked(value: string): void {
    this.historyLocked.set(value === 'all' ? null : value === 'locked');
    this.loadHistory();
  }

  /** The buttons of each row: of a saved register (open, audit, lock) and of a section not yet marked (open). */
  @ViewChild('savedActions', { static: true }) private readonly savedActions!: TemplateRef<DataTableCellContext<AttendanceRegisterSummaryDto>>;
  @ViewChild('reasonCell', { static: true }) private readonly reasonCell!: TemplateRef<DataTableCellContext<{ reason?: string }>>;
  @ViewChild('openUnmarkedAction', { static: true }) private readonly openUnmarkedAction!: TemplateRef<DataTableCellContext<UnmarkedSectionDto>>;

  /** The sections not yet marked on the register's day (EDP-33). Null while it loads. */
  protected readonly unmarked = signal<readonly UnmarkedSectionDto[] | null>(null);

  protected readonly unmarkedColumns: DataTableColumn<UnmarkedSectionDto>[] = [
    { key: 'section', header: $localize`:@@attendance.colSection:Section`, valueFn: (r) => r.sectionName },
    { key: 'campus', header: $localize`:@@attendance.colCampus:Campus`, valueFn: (r) => r.campusName },
  ];

  protected readonly historyColumns: DataTableColumn<AttendanceRegisterSummaryDto>[] = [
    { key: 'date', header: $localize`:@@attendance.colDate:Date`, valueFn: (r) => dateKey(fromApiDate(r.date)) },
    { key: 'section', header: $localize`:@@attendance.colSection:Section`, valueFn: (r) => r.sectionName },
    { key: 'campus', header: $localize`:@@attendance.colCampus:Campus`, valueFn: (r) => r.campusName },
    { key: 'state', header: $localize`:@@attendance.colLockState:State`, valueFn: (r) => (r.locked ? $localize`:@@attendance.stateLocked:Locked` : $localize`:@@attendance.stateOpen:Open`) },
    { key: 'markedBy', header: $localize`:@@attendance.colMarkedBy:Marked by`, valueFn: (r) => r.markedBy ?? '' },
    { key: 'present', header: $localize`:@@attendance.statusPresent:Present`, valueFn: (r) => r.counts.present },
    { key: 'absent', header: $localize`:@@attendance.statusAbsent:Absent`, valueFn: (r) => r.counts.absent },
    { key: 'late', header: $localize`:@@attendance.statusLate:Late`, valueFn: (r) => r.counts.late },
    { key: 'halfDay', header: $localize`:@@attendance.statusHalfDay:Half day`, valueFn: (r) => r.counts.halfDay },
    { key: 'excused', header: $localize`:@@attendance.statusExcused:Excused`, valueFn: (r) => r.counts.excused },
    { key: 'percent', header: $localize`:@@attendance.colPercent:Attendance %`, valueFn: (r) => r.counts.percentage ?? '' },
  ];

  /** Opens a row's section on its day in the register form, then the roll. A not-yet-marked row uses the form's day. */
  protected openListed(row: OpenableRow): void {
    const date = row.date ? dateKey(fromApiDate(row.date)) : (this.form.getRawValue().date || dateKey(new Date()));
    this.form.patchValue({ sectionId: row.sectionId, date });
    this.open();
  }

  /** Locks a saved register from its row (EDP-33, Lock). The principal's Approve right is checked on the server. */
  protected lockRow(row: AttendanceRegisterSummaryDto): void {
    this.api.setRegisterLock(row.registerId, true).subscribe({
      next: () => {
        this.toast.success($localize`:@@attendance.lockedToast:Register locked.`);
        this.loadHistory();
      },
      error: (error: unknown) => this.errors.set(problemMessages(error)),
    });
  }

  /** Shows the correction log of one saved register: its section and its day (EDP-33, View audit). */
  /** Opens the audit of one saved register: its corrections and lock changes on its day (EDP-34). */
  protected viewAudit(row: OpenableRow): void {
    const date = row.date ? dateKey(fromApiDate(row.date)) : (this.form.getRawValue().date || dateKey(new Date()));
    this.dialog.open(AttendanceAuditDialogComponent, {
      data: { sectionId: row.sectionId, sectionName: row.sectionName ?? '', date, correctionColumns: this.correctionColumns, lockColumns: this.lockColumns },
      width: 'min(960px, 96vw)',
      maxWidth: '96vw',
    });
  }

  ngOnInit(): void {
    // A link from My Teaching Day opens one section's register for a day (EDP-63, one-click homeroom attendance).
    const link = this.route.snapshot.queryParamMap;
    const linkedSection = link.get('sectionId');
    if (linkedSection) {
      this.form.patchValue({ sectionId: linkedSection, date: link.get('date') ?? dateKey(new Date()) });
      this.open();
    }
    // Opened from a lesson (mine=1): the picker lists the teacher's own sections, and opens directly when there is one.
    this.mineOnly = link.get('mine') === '1';
    if (this.mineOnly) {
      const date = link.get('date') ?? dateKey(new Date());
      this.form.patchValue({ date });
      this.teachingDay.listRegisters().subscribe({
        next: (rows) => {
          this.ownSections.set(rows.map((row) => ({ sectionId: row.sectionId, name: row.sectionName })));
          if (rows.length === 1) {
            this.form.patchValue({ sectionId: rows[0].sectionId });
            this.open();
          }
        },
        error: (error: unknown) => this.errors.set(problemMessages(error)),
      });
    }
    this.historyColumns.push({ key: 'actions', header: $localize`:@@attendance.colAction:Action`, sortable: false, cell: this.savedActions });
    // A long reason without spaces wraps inside its cell instead of stretching the table.
    for (const columns of [this.correctionColumns, this.lockColumns] as DataTableColumn<{ reason?: string }>[][]) {
      const at = columns.findIndex((column) => column.key === 'reason');
      columns[at] = { ...columns[at], cell: this.reasonCell };
    }
    this.unmarkedColumns.push({ key: 'open', header: $localize`:@@attendance.colAction:Action`, sortable: false, cell: this.openUnmarkedAction });
    this.sectionsClient.getSections().subscribe({
      next: (list) => this.sections.set(list),
      error: () => this.sections.set([]),
    });
    // The filter lists need rights a teacher may not have; without them the calls would only be refused.
    if (this.rights.can(MODULE_CODES.campus, AccessRight.View)) {
      loadCampusOptions(this.campusesClient, this.campusOptions, () => undefined);
    }
    if (this.rights.can(MODULE_CODES.staff, AccessRight.View)) {
      this.peopleClient.getUserDetails(undefined).subscribe({
        next: (people) => this.changerOptions.set(people.map((person) => ({ id: person.id, name: `${person.firstName} ${person.lastName}` }))),
        error: () => this.changerOptions.set([]),
      });
    }
    // The lists show at once; opening a register reloads them for its section.
    if (!linkedSection) {
      this.loadHistory();
    }
  }

  /** The staff who may have changed a mark, for the "Changed by" filter (EDP-34). */
  protected readonly changerOptions = signal<readonly { id: string; name: string }[]>([]);

  /** The person the correction log is filtered to, or null for everyone (EDP-34). */
  protected readonly correctionChangedById = signal<string | null>(null);

  /** The section the correction log is filtered to, or null for every section the user may see (EDP-34). */
  protected readonly correctionSectionId = signal<string | null>(null);

  protected setCorrectionSection(sectionId: string | null): void {
    this.correctionSectionId.set(sectionId);
    this.loadCorrections();
  }

  /** The student whose correction timeline is shown, or null for the whole section (EDP-34). */
  protected readonly correctionStudentId = signal<string | null>(null);

  /** Shows one student's corrections, oldest to newest with the reasons (EDP-34 timeline). */
  protected setCorrectionStudent(studentId: string | null): void {
    this.correctionStudentId.set(studentId);
    this.loadCorrections();
  }

  /** Filters the correction log to the changes one person made and reloads it (EDP-34). */
  protected setCorrectionChangedBy(personId: string | null): void {
    this.correctionChangedById.set(personId);
    this.loadCorrections();
  }

  /** The campuses for the correction log filter (EDP-34). */
  protected readonly campusOptions = signal<readonly CampusOption[]>([]);

  /** The campus the lists and the correction log are filtered to, or null for all campuses (EDP-34, EDP-50). */
  protected readonly correctionCampusId = signal<string | null>(requestedCampusId());

  /** The unmarked sections and saved registers, narrowed to the chosen campus. */
  protected readonly unmarkedRows = computed(() => this.ofChosenCampus(this.unmarked() ?? []));
  protected readonly historyRows = computed(() => this.ofChosenCampus(this.history() ?? []));

  private ofChosenCampus<T extends { readonly campusId: string }>(rows: readonly T[]): T[] {
    const campusId = this.correctionCampusId();
    return rows.filter((row) => campusId === null || row.campusId === campusId);
  }

  /** Filters the correction log to one campus and reloads it (EDP-34). */
  protected setCorrectionCampus(campusId: string | null): void {
    this.correctionCampusId.set(campusId);
    this.loadCorrections();
  }

  /** Opens the register of the chosen section and day. A future date is refused before any request is sent. */
  protected open(): void {
    const value = this.form.getRawValue();
    this.form.markAllAsTouched();
    if (this.form.invalid) {
      return;
    }

    this.errors.set([]);
    this.loadError.set(null);
    this.busy.set(true);
    this.api.openRegister(value.sectionId ?? '', value.date ?? '').subscribe({
      next: (register) => {
        this.busy.set(false);
        this.register.set(register);
        this.rows.set(
          register.students.map((student) => ({
            studentId: student.studentId,
            name: student.name,
            onApprovedLeave: student.onApprovedLeave,
            rollNumber: student.rollNumber ?? null,
            savedStatus: student.status,
            status: student.status,
            remarks: student.remarks ?? '',
          }))
        );
        this.correctionSectionId.set(register.sectionId);
        this.loadHistory();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.register.set(null);
        this.rows.set([]);
        this.loadError.set(problemMessages(error)[0]);
      },
    });
  }

  /** Changes one student's status. Rows are found by student, so a change never sees a stale row. */
  protected setStatus(studentId: string, status: AttendanceStatus): void {
    this.rows.update((rows) => rows.map((r) => (r.studentId === studentId ? { ...r, status } : r)));
  }

  protected setRemarks(studentId: string, remarks: string): void {
    this.rows.update((rows) => rows.map((r) => (r.studentId === studentId ? { ...r, remarks } : r)));
  }

  /** Saves the statuses of the whole roll. The server refuses a closed period or a changed roll, and the errors show here. */
  protected save(): void {
    const register = this.register();
    if (!register || !this.canSave()) {
      return;
    }

    const value = this.form.getRawValue();
    const marks: AttendanceMarkRequest[] = this.rows().map((row) => ({
      studentId: row.studentId,
      status: row.status,
      remarks: row.remarks.trim() === '' ? undefined : row.remarks.trim(),
    }));

    this.busy.set(true);
    this.errors.set([]);
    const reason = this.needsReason() ? this.correctionReason().trim() : undefined;
    this.api.saveRegister(register.sectionId, value.date ?? '', marks, reason).subscribe({
      next: () => {
        this.busy.set(false);
        this.correctionReason.set('');
        this.toast.success($localize`:@@attendance.saved:Register saved.`);
        this.open();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }

  /** Locks the saved register so teachers cannot change it, or unlocks it. The principal's right is checked by the server. */
  protected toggleLock(): void {
    const register = this.register();
    if (!register?.registerId) {
      return;
    }

    const locking = !this.registerLocked();
    const reason = this.unlockReason().trim();
    this.busy.set(true);
    this.api.setRegisterLock(register.registerId, locking, locking ? undefined : reason).subscribe({
      next: () => {
        this.busy.set(false);
        this.unlockReason.set('');
        this.toast.success(locking ? $localize`:@@attendance.lockedToast:Register locked.` : $localize`:@@attendance.unlockedToast:Register unlocked.`);
        this.open();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }

  /** Sets one end of the correction log's date range and reloads the log (EDP-34). */
  protected setCorrectionDate(end: 'from' | 'to', value: string): void {
    if (end === 'from') this.correctionFrom.set(value || null);
    else this.correctionTo.set(value || null);
    this.loadCorrections();
  }

  /** The correction audit log of the section in the chosen date range (EDP-34). */
  private loadCorrections(): void {
    this.corrections.set(null);
    this.api
      .listCorrections(this.correctionSectionId(), this.correctionFrom(), this.correctionTo(), this.correctionCampusId(), this.correctionChangedById(), this.correctionStudentId())
      .subscribe({
      next: (rows) => this.corrections.set(rows),
      error: () => this.corrections.set([]),
    });
  }

  /** The saved registers and the correction log of the section, shown under the roll. */
  private loadHistory(): void {
    const sectionId = this.form.getRawValue().sectionId ?? '';
    const day = this.form.getRawValue().date || dateKey(new Date());
    this.api.listUnmarked(day).subscribe({
      next: (rows) => this.unmarked.set(rows),
      error: () => this.unmarked.set([]),
    });
    this.api.listRegisters(sectionId, this.historyFrom(), this.historyTo(), this.historyLocked()).subscribe({
      next: (rows) => this.history.set(rows),
      error: () => this.history.set([]),
    });
    this.loadCorrections();
    this.api.listLockHistory(sectionId).subscribe({
      next: (rows) => this.lockHistory.set(rows),
      error: () => this.lockHistory.set([]),
    });
  }
}
