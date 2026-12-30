import { ComponentType } from '@angular/cdk/portal';
import { ChangeDetectionStrategy, Component, computed, inject, signal, TemplateRef, viewChild } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { LocalDatePipe } from '../../core/i18n/local-date.pipe';
import { problemMessages } from '../../core/http/problem-details';
import { RightsService } from '../../core/rights/rights.service';
import { CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { FORM_DIALOG } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import {
  AccessRight,
  CampusesClient,
  DataLocksClient,
  IPeriodLockChangeDto,
  IPeriodLockDto,
  ModuleCode,
  RelockPeriodCommand,
} from '../../web-api-client';
import { DataLockCutoffData, DataLockCutoffDialog } from './data-lock-cutoff.dialog';
import { DataLockUnlockDialog } from './data-lock-unlock.dialog';
import { apiDateToKey } from './data-locks.logic';
import { changeKindLabel, moduleGroupLabel, sectionLabel } from './data-locks.labels';

/** A section as the table shows it. */
interface SectionRow extends IPeriodLockDto {
  readonly label: string;
  readonly group: string;
}

/**
 * Period data locks (EDP-6): each operational section of a campus has a cutoff date that stops writes dated on or before it.
 * A user who may edit sets the cutoff; a user with the Approve right opens a section for a short, reasoned unlock or ends one.
 * The history of the campus is listed below. The server checks every rule again.
 */
@Component({
  selector: 'app-data-locks-page',
  imports: [
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatSelectModule,
    LocalDatePipe,
    DataTableComponent,
    EmptyStateComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './data-locks.page.html',
  styleUrl: './data-locks.page.css',
})
export class DataLocksPage {
  private readonly locks = inject(DataLocksClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly dialog = inject(MatDialog);
  private readonly rights = inject(RightsService);
  private readonly toast = inject(ToastService);

  /** Setting a cutoff needs Edit; opening a closed section for a time, or ending that, needs Approve. The server checks both. */
  protected readonly canEdit = computed(() => this.rights.can(ModuleCode.DataLocks, AccessRight.Edit));
  protected readonly canApprove = computed(() => this.rights.can(ModuleCode.DataLocks, AccessRight.Approve));

  protected readonly campuses = signal<readonly CampusOption[]>([]);
  /** The campus whose locks are shown. Locks are campus-scoped, so one is always chosen. */
  readonly campusId = signal<string | null>(null);
  readonly sections = signal<readonly IPeriodLockDto[] | null>(null);
  readonly history = signal<readonly IPeriodLockChangeDto[] | null>(null);
  readonly loadError = signal<string | null>(null);
  protected readonly busy = signal(false);
  readonly rows = computed<readonly SectionRow[]>(() =>
    (this.sections() ?? [])
      .map((section) => ({ ...section, label: sectionLabel(section.section), group: moduleGroupLabel(section.section) })),
  );

  private readonly actionsCell = viewChild.required<TemplateRef<DataTableCellContext<SectionRow>>>('actionsCell');
  private readonly updatedAtCell = viewChild.required<TemplateRef<DataTableCellContext<SectionRow>>>('updatedAtCell');

  /** The name of the campus whose locks are shown, for the Campus column (EDP-6). */
  protected readonly campusName = computed(() => this.campuses().find((campus) => campus.id === this.campusId())?.name ?? '');

  protected readonly columns = computed<DataTableColumn<SectionRow>[]>(() => [
    { key: 'section', header: $localize`:@@dataLocks.colSection:Section`, valueFn: (row) => row.label },
    { key: 'group', filter: true, header: $localize`:@@dataLocks.colGroup:Module group`, valueFn: (row) => row.group },
    { key: 'campus', header: $localize`:@@dataLocks.colCampus:Campus`, valueFn: () => this.campusName() },
    { key: 'cutoff', header: $localize`:@@dataLocks.colCutoff:Cutoff date`, valueFn: (row) => this.dateText(row.cutoffDate) },
    { key: 'status', filter: (row) => this.stateText(row), header: $localize`:@@dataLocks.colStatus:Status`, valueFn: (row) => this.statusText(row) },
    { key: 'updatedBy', header: $localize`:@@dataLocks.colUpdatedBy:Last updated by`, valueFn: (row) => row.lastUpdatedBy ?? '' },
    { key: 'updatedAt', header: $localize`:@@dataLocks.colUpdatedAt:Last updated at`, cell: this.updatedAtCell() },
    { key: 'actions', header: $localize`:@@common.actions:Actions`, sortable: false, align: 'right', cell: this.actionsCell() },
  ]);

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

  /** Locks every section of one module group on the campus to one date (EDP-6). */
  protected lockGroup(): void {
    this.open(DataLockCutoffDialog, { section: null }, $localize`:@@dataLocks.groupDone:The sections of the group are locked to that date.`);
  }

  protected setCutoff(row: SectionRow): void {
    this.open(DataLockCutoffDialog, { section: row.section }, $localize`:@@dataLocks.cutoffSaved:Cutoff date saved.`);
  }

  protected unlock(row: SectionRow): void {
    this.open(DataLockUnlockDialog, { section: row.section }, $localize`:@@dataLocks.unlockGranted:Section opened for writes.`);
  }

  /** Opens a form on the chosen campus, and reads the locks again once it has saved. */
  private open<T>(dialog: ComponentType<T>, target: Pick<DataLockCutoffData, 'section'>, done: string): void {
    const data = { ...target, campusId: this.campusId()!, campusName: this.campusName(), sections: this.sections() ?? [] };
    this.dialog
      .open<T, unknown, boolean>(dialog, { ...FORM_DIALOG, data })
      .afterClosed()
      .subscribe((saved) => {
        if (saved) {
          this.toast.success(done);
          this.load();
        }
      });
  }

  protected relock(row: SectionRow): void {
    this.busy.set(true);
    this.locks.relock(undefined, new RelockPeriodCommand({ campusId: this.campusId()!, section: row.section })).subscribe({
      next: () => {
        this.busy.set(false);
        this.toast.success($localize`:@@dataLocks.relocked:The section is closed again.`);
        this.load();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.toast.error(error);
      },
    });
  }

  protected changeText(change: IPeriodLockChangeDto): string {
    return changeKindLabel(change.kind);
  }

  protected dateText(value: Date | undefined): string {
    return value ? apiDateToKey(value) : $localize`:@@dataLocks.notSet:Not set`;
  }

  /** The status without the end time of an unlock, so the status filter offers one choice for every open section (EDP-6). */
  private stateText(row: IPeriodLockDto): string {
    return row.isUnlocked ? $localize`:@@dataLocks.stateOpen:Temp unlocked` : this.statusText(row);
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
}
