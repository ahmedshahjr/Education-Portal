import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { MODULE_CODES } from '../../core/modules/modules.service';
import { RightsService } from '../../core/rights/rights.service';
import { CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { loadCampusOptions } from '../../shared/components/campus-filter/load-campus-options';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { ToastService } from '../../shared/services/toast.service';
import { AccessRight, AttendanceLockChangeDto, AttendanceRegisterSummaryDto, CampusesClient, DailyRegisterDto, SectionListItemDto, SectionsClient, UnmarkedSectionDto } from '../../web-api-client';
import { dateKey, fromApiDate } from '../academic-calendar/academic-calendar.logic';
import { pickerControl, pickerErrorState, toPickerDate } from '../../shared/date/picker-date';
import { AcademicsLookups } from '../academics/academics-lookups.service';
import { AttendanceRegisterApi } from './attendance-register.api';
import { AttendanceLockHistoryComponent } from './attendance-lock-history.component';
import { AttendanceRollComponent } from './attendance-roll.component';
import { AttendanceSavedRegistersComponent } from './attendance-saved-registers.component';
import { AttendanceUnmarkedSectionsComponent } from './attendance-unmarked-sections.component';
import { MyTeachingDayApi } from '../my-teaching-day/my-teaching-day.api';
import { sectionLabels } from './section-labels';

import { notInFutureValidator, todayKey } from './attendance-register.logic';
import { requestedCampusId } from '../../shared/components/campus-filter/requested-campus';

/** A section choice in the register picker. */
interface PickerSection {
  readonly sectionId: string;
  readonly name: string;
}

/** A row that can be opened: a saved register (with its day) or a section not yet marked (on the form's day). */
type OpenableRow = { readonly sectionId: string; readonly sectionName?: string; readonly date?: Date };


/**
 * The daily attendance register (EDP-33): a teacher opens a section's roll for a day, every student is Present by default,
 * the exceptions are changed and the register is saved. A date in the future and a closed period are refused, here as on the
 * server, and the saved registers of the section are listed below.
 */
@Component({
  selector: 'app-attendance-register-page',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatDatepickerModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    PageHeaderComponent,
    AttendanceRollComponent,
    AttendanceLockHistoryComponent,
    AttendanceSavedRegistersComponent,
    AttendanceUnmarkedSectionsComponent,
  ],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './attendance-register.page.html',
  styleUrl: '../academics/academics.css',
})
export class AttendanceRegisterPage implements OnInit {
  private readonly api = inject(AttendanceRegisterApi);
  private readonly campusesClient = inject(CampusesClient);
  private readonly sectionsClient = inject(SectionsClient);
  private readonly toast = inject(ToastService);
  private readonly route = inject(ActivatedRoute);
  private readonly teachingDay = inject(MyTeachingDayApi);
  private readonly rights = inject(RightsService);

  protected readonly today = todayKey();
  protected readonly maxDate = toPickerDate(this.today);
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
  private readonly labels = computed(() => sectionLabels(this.sections()));

  /** A section's class and section name; the plain name from the server until the sections are loaded. */
  protected readonly sectionLabel = (sectionId: string, name: string): string => this.labels().get(sectionId) ?? name;

  /** The section choices in the picker: every section, or only the teacher's own when opened from My Teaching Day. */
  protected readonly pickerSections = computed<readonly PickerSection[]>(() => {
    const choices = this.mineOnly ? this.ownSections() : this.sections();
    return choices.map((section) => ({ sectionId: section.sectionId, name: this.sectionLabel(section.sectionId, section.name) }));
  });

  /** The register opened, or null before one is opened. */
  protected readonly register = signal<DailyRegisterDto | null>(null);
  protected readonly history = signal<readonly AttendanceRegisterSummaryDto[] | null>(null);
  /** The lock and unlock history of the section, with the unlock reasons (EDP-34). */
  protected readonly lockHistory = signal<readonly AttendanceLockChangeDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly busy = signal(false);

  /** Locking and unlocking need the Approve right; the server checks it again (EDP-34). */
  protected readonly canLock = computed(() => this.rights.can(MODULE_CODES.attendance, AccessRight.Approve));
  /** The lock filter of the saved registers: null shows both, true only locked, false only open. */
  protected readonly historyLocked = signal<boolean | null>(null);

  /** The date range of the saved registers: from and to, as the register dates. */
  protected readonly historyFrom = signal<string | null>(null);
  protected readonly historyTo = signal<string | null>(null);

  protected setHistoryFrom(value: string | null): void {
    this.historyFrom.set(value);
    this.loadHistory();
  }

  protected setHistoryTo(value: string | null): void {
    this.historyTo.set(value);
    this.loadHistory();
  }

  protected setHistoryLocked(value: boolean | null): void {
    this.historyLocked.set(value);
    this.loadHistory();
  }

  /** The sections not yet marked on the register's day (EDP-33). Null while it loads. */
  protected readonly unmarked = signal<readonly UnmarkedSectionDto[] | null>(null);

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
    this.sectionsClient.getSections().subscribe({
      next: (list) => this.sections.set(list),
      error: () => this.sections.set([]),
    });
    // The filter lists need rights a teacher may not have; without them the calls would only be refused.
    if (this.rights.can(MODULE_CODES.campus, AccessRight.View)) {
      loadCampusOptions(this.campusesClient, this.campusOptions, () => undefined);
    }
    // The lists show at once; opening a register reloads them for its section.
    if (!linkedSection) {
      this.loadHistory();
    }
  }

  /** The campuses for the list filter (EDP-50). */
  protected readonly campusOptions = signal<readonly CampusOption[]>([]);

  /** The campus the lists are filtered to, or null for all campuses (EDP-50). */
  protected readonly campusId = signal<string | null>(requestedCampusId());

  /** The unmarked sections and saved registers, narrowed to the chosen campus. */
  protected readonly unmarkedRows = computed(() => this.ofChosenCampus(this.unmarked() ?? []));
  protected readonly historyRows = computed(() => this.ofChosenCampus(this.history() ?? []));

  private ofChosenCampus<T extends { readonly campusId: string }>(rows: readonly T[]): T[] {
    const campusId = this.campusId();
    return rows.filter((row) => campusId === null || row.campusId === campusId);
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
        this.loadHistory();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.register.set(null);
        this.loadError.set(problemMessages(error)[0]);
      },
    });
  }

  /** The saved registers and the lock history of the section, shown under the roll. */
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
    this.api.listLockHistory(sectionId).subscribe({
      next: (rows) => this.lockHistory.set(rows),
      error: () => this.lockHistory.set([]),
    });
  }
}
