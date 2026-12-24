import { ChangeDetectionStrategy, Component, computed, inject, signal, TemplateRef, viewChild } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { Observable } from 'rxjs';
import { fromPickerDate, pickerControl, pickerErrorState, toPickerDate } from '../../shared/date/picker-date';
import { LocalDatePipe } from '../../core/i18n/local-date.pipe';
import { problemMessages } from '../../core/http/problem-details';
import { CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { ToastService } from '../../shared/services/toast.service';
import {
  BulkSetPeriodCutoffCommand,
  CampusesClient,
  DataLockGroup,
  DataLockSection,
  DataLocksClient,
  GrantPeriodUnlockCommand,
  IPeriodLockChangeDto,
  IPeriodLockDto,
  RelockPeriodCommand,
  SetPeriodCutoffCommand,
} from '../../web-api-client';
import {
  apiDateToKey,
  DEFAULT_UNLOCK_HOURS,
  fromDateKey,
  isBackwardMove,
  MAX_UNLOCK_HOURS,
  REASON_MAX_LENGTH,
  toDateKey,
} from './data-locks.logic';
import { changeKindLabel, groupLabel, groupOfSection, LOCK_GROUPS, moduleGroupLabel, sectionLabel } from './data-locks.labels';

/** A section as the table shows it: its lock state and the forms it can open. */
interface SectionRow extends IPeriodLockDto {
  readonly label: string;
  readonly group: string;
}

/**
 * Period data locks (EDP-6): each operational section of a campus has a cutoff date that stops writes dated on or before it.
 * A user who may edit sets the cutoff; a user with the Approve right opens a section for a short, reasoned unlock or ends one.
 * The history of the campus is listed below. The server checks every rule again; the form mirrors its limits first.
 */
@Component({
  selector: 'app-data-locks-page',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatDatepickerModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    LocalDatePipe,
    DataTableComponent,
    EmptyStateComponent,
  ],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './data-locks.page.html',
  styleUrl: './data-locks.page.css',
})
export class DataLocksPage {
  private readonly locks = inject(DataLocksClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly formBuilder = inject(FormBuilder);
  private readonly toast = inject(ToastService);

  protected readonly campuses = signal<readonly CampusOption[]>([]);
  /** The campus whose locks are shown. Locks are campus-scoped, so one is always chosen. */
  readonly campusId = signal<string | null>(null);
  readonly sections = signal<readonly IPeriodLockDto[] | null>(null);
  readonly history = signal<readonly IPeriodLockChangeDto[] | null>(null);
  readonly loadError = signal<string | null>(null);
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  /** The section whose form is open, and which form. */
  readonly editing = signal<{ section: DataLockSection; mode: 'cutoff' | 'unlock' } | null>(null);
  protected readonly maxReason = REASON_MAX_LENGTH;
  protected readonly maxHours = MAX_UNLOCK_HOURS;

  /** The module group the list is filtered to, or null for all groups (EDP-6). */
  protected readonly groupFilter = signal<string | null>(null);

  /** The state the list is filtered to: all, locked, unlocked or temporarily open (EDP-6). */
  protected readonly stateFilter = signal<'all' | 'locked' | 'unlocked' | 'open'>('all');

  /** The module groups present in the campus's sections, for the group filter. */
  protected readonly groupOptions = computed(() => [...new Set((this.sections() ?? []).map((s) => moduleGroupLabel(s.section)))]);

  readonly rows = computed<readonly SectionRow[]>(() =>
    (this.sections() ?? [])
      .map((section) => ({ ...section, label: sectionLabel(section.section), group: moduleGroupLabel(section.section) }))
      .filter((row) => this.groupFilter() === null || row.group === this.groupFilter())
      .filter((row) => this.matchesState(row))
  );

  private matchesState(row: IPeriodLockDto): boolean {
    switch (this.stateFilter()) {
      case 'locked':
        return !!row.cutoffDate && !row.isUnlocked;
      case 'unlocked':
        return !row.cutoffDate && !row.isUnlocked;
      case 'open':
        return row.isUnlocked;
      default:
        return true;
    }
  }

  private readonly actionsCell = viewChild.required<TemplateRef<DataTableCellContext<SectionRow>>>('actionsCell');
  private readonly updatedAtCell = viewChild.required<TemplateRef<DataTableCellContext<SectionRow>>>('updatedAtCell');

  /** The name of the campus whose locks are shown, for the Campus column (EDP-6). */
  protected readonly campusName = computed(() => this.campuses().find((campus) => campus.id === this.campusId())?.name ?? '');

  protected readonly columns = computed<DataTableColumn<SectionRow>[]>(() => [
    { key: 'section', header: $localize`:@@dataLocks.colSection:Section`, valueFn: (row) => row.label },
    { key: 'group', header: $localize`:@@dataLocks.colGroup:Module group`, valueFn: (row) => row.group },
    { key: 'campus', header: $localize`:@@dataLocks.colCampus:Campus`, valueFn: () => this.campusName() },
    { key: 'cutoff', header: $localize`:@@dataLocks.colCutoff:Cutoff date`, valueFn: (row) => this.dateText(row.cutoffDate) },
    { key: 'status', header: $localize`:@@dataLocks.colStatus:Status`, valueFn: (row) => this.statusText(row) },
    { key: 'updatedBy', header: $localize`:@@dataLocks.colUpdatedBy:Last updated by`, valueFn: (row) => row.lastUpdatedBy ?? '' },
    { key: 'updatedAt', header: $localize`:@@dataLocks.colUpdatedAt:Last updated at`, cell: this.updatedAtCell() },
    { key: 'actions', header: $localize`:@@common.actions:Actions`, sortable: false, align: 'right', cell: this.actionsCell() },
  ]);

  /** The group lock form: one module group, one last closed day for all its sections, and a reason when any moves back. */
  protected readonly toPickerDate = toPickerDate;
  protected readonly fromPickerDate = fromPickerDate;
  protected readonly pickerErrorState = pickerErrorState;
  protected readonly pickerControl = pickerControl;
  readonly groupForm = this.formBuilder.nonNullable.group({
    group: ['' as DataLockGroup | '', [Validators.required]],
    cutoffDate: ['', Validators.required],
    reason: ['', [Validators.maxLength(REASON_MAX_LENGTH)]],
  });

  protected readonly groups = LOCK_GROUPS;
  protected readonly groupErrors = signal<readonly string[]>([]);

  protected groupName(group: DataLockGroup): string {
    return groupLabel(group);
  }

  /** Locks every section of the chosen module group on the campus to the date (EDP-6). */
  lockGroup(): void {
    const campus = this.campusId();
    const value = this.groupForm.getRawValue();
    this.groupErrors.set([]);
    if (!campus) {
      return;
    }
    this.groupForm.controls.cutoffDate.setErrors(this.isFutureCutoff(value.cutoffDate) ? { future: true } : null);
    const movesBack = (this.sections() ?? []).some(
      (row) => value.group !== '' && groupOfSection(row.section) === value.group && isBackwardMove(apiDateToKey(row.cutoffDate), value.cutoffDate)
    );
    this.groupForm.controls.reason.setErrors(movesBack && value.reason.trim() === '' ? { required: true } : null);
    if (this.groupForm.invalid || value.group === '' || !fromDateKey(value.cutoffDate)) {
      this.groupForm.markAllAsTouched();
      return;
    }

    this.busy.set(true);
    this.locks
      .setGroupCutoff(
        undefined,
        new BulkSetPeriodCutoffCommand({
          campusId: campus,
          group: value.group,
          cutoffDate: fromDateKey(value.cutoffDate),
          reason: value.reason.trim() || undefined,
        })
      )
      .subscribe({
        next: () => {
          this.busy.set(false);
          this.toast.success($localize`:@@dataLocks.groupDone:The sections of the group are locked to that date.`);
          this.groupForm.reset({ group: '', cutoffDate: '', reason: '' });
          this.load();
        },
        error: (error: unknown) => {
          this.busy.set(false);
          this.groupErrors.set(problemMessages(error));
        },
      });
  }

  /** The cutoff form: the date (`yyyy-MM-dd`) and an optional reason, required when the date moves backward. */
  readonly cutoffForm = this.formBuilder.nonNullable.group({
    cutoffDate: ['', Validators.required],
    reason: ['', [Validators.maxLength(REASON_MAX_LENGTH)]],
  });

  /** The unlock form: a reason (required) and the hours the window lasts. */
  readonly unlockForm = this.formBuilder.nonNullable.group({
    reason: ['', [Validators.required, Validators.maxLength(REASON_MAX_LENGTH)]],
    hours: [DEFAULT_UNLOCK_HOURS, [Validators.required, Validators.min(1), Validators.max(MAX_UNLOCK_HOURS)]],
  });

  constructor() {
    this.campusesClient.getCampuses().subscribe({
      next: (campuses) => {
        this.campuses.set(campuses.map((campus) => ({ id: campus.id, name: campus.name })));
        if (campuses.length === 1) {
          this.selectCampus(campuses[0].id);
        }
      },
      error: () => this.campuses.set([]),
    });
  }

  selectCampus(id: string | null): void {
    this.campusId.set(id);
    this.editing.set(null);
    this.load();
  }

  load(): void {
    const campus = this.campusId();
    if (!campus) {
      this.sections.set(null);
      this.history.set(null);
      return;
    }
    this.loadError.set(null);
    this.locks.getLocks(undefined, campus).subscribe({
      next: (sections) => this.sections.set(sections),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
    this.locks.getHistory(undefined, campus, undefined).subscribe({
      next: (changes) => this.history.set(changes),
      error: () => this.history.set([]),
    });
  }

  startCutoff(row: SectionRow): void {
    this.errors.set([]);
    this.cutoffForm.reset({ cutoffDate: apiDateToKey(row.cutoffDate), reason: '' });
    this.editing.set({ section: row.section, mode: 'cutoff' });
  }

  startUnlock(row: SectionRow): void {
    this.errors.set([]);
    this.unlockForm.reset({ reason: '', hours: DEFAULT_UNLOCK_HOURS });
    this.editing.set({ section: row.section, mode: 'unlock' });
  }

  cancel(): void {
    this.errors.set([]);
    this.editing.set(null);
  }

  /** The cutoff date is never in the future (today is the local day of the browser). */
  protected isFutureCutoff(key: string): boolean {
    return key > toDateKey(new Date());
  }

  saveCutoff(): void {
    const open = this.editing();
    const campus = this.campusId();
    if (!open || !campus) {
      return;
    }
    const value = this.cutoffForm.getRawValue();
    const current = this.sections()?.find((row) => row.section === open.section)?.cutoffDate;
    const currentKey = apiDateToKey(current);
    this.cutoffForm.controls.reason.setErrors(null);
    this.cutoffForm.controls.cutoffDate.setErrors(this.isFutureCutoff(value.cutoffDate) ? { future: true } : null);
    if (isBackwardMove(currentKey, value.cutoffDate) && value.reason.trim() === '') {
      this.cutoffForm.controls.reason.setErrors({ required: true });
    }
    if (this.cutoffForm.invalid || !fromDateKey(value.cutoffDate)) {
      this.cutoffForm.markAllAsTouched();
      return;
    }
    const request = new SetPeriodCutoffCommand({
      campusId: campus,
      section: open.section,
      cutoffDate: fromDateKey(value.cutoffDate),
      reason: value.reason.trim() || undefined,
    });
    this.run(this.locks.setCutoff(undefined, request), $localize`:@@dataLocks.cutoffSaved:Cutoff date saved.`, () => this.editing.set(null));
  }

  saveUnlock(): void {
    const open = this.editing();
    const campus = this.campusId();
    if (!open || !campus) {
      return;
    }
    if (this.unlockForm.invalid) {
      this.unlockForm.markAllAsTouched();
      return;
    }
    const value = this.unlockForm.getRawValue();
    const request = new GrantPeriodUnlockCommand({
      campusId: campus,
      section: open.section,
      reason: value.reason.trim(),
      durationHours: value.hours,
    });
    this.run(this.locks.grantUnlock(undefined, request), $localize`:@@dataLocks.unlockGranted:Section opened for writes.`, () =>
      this.editing.set(null)
    );
  }

  relock(row: SectionRow): void {
    const campus = this.campusId();
    if (!campus) {
      return;
    }
    this.run(
      this.locks.relock(undefined, new RelockPeriodCommand({ campusId: campus, section: row.section })),
      $localize`:@@dataLocks.relocked:The section is closed again.`
    );
  }

  protected changeText(change: IPeriodLockChangeDto): string {
    return changeKindLabel(change.kind);
  }

  protected dateText(value: Date | undefined): string {
    return value ? apiDateToKey(value) : $localize`:@@dataLocks.notSet:Not set`;
  }

  protected statusText(row: IPeriodLockDto): string {
    if (row.isUnlocked) {
      const until = row.unlockedUntil ? new Date(row.unlockedUntil).toLocaleString() : '';
      return until
        ? $localize`:@@dataLocks.statusOpenUntil:Temp unlocked until ${until}:until:`
        : $localize`:@@dataLocks.statusOpen:Open for a time`;
    }
    return row.cutoffDate ? $localize`:@@dataLocks.statusClosed:Closed` : $localize`:@@dataLocks.statusNone:Not locked`;
  }

  private run(request: Observable<unknown>, done: string, after?: () => void): void {
    this.busy.set(true);
    this.errors.set([]);
    request.subscribe({
      next: () => {
        this.busy.set(false);
        this.toast.success(done);
        after?.();
        this.load();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}

