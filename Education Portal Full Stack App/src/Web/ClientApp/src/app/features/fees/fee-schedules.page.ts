import { ChangeDetectionStrategy, Component, computed, inject, signal, TemplateRef, viewChild } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { RouterLink } from '@angular/router';
import { problemMessages } from '../../core/http/problem-details';
import { RightsService } from '../../core/rights/rights.service';
import { AppIconComponent } from '../../shared/components/app-icon/app-icon.component';
import { CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { loadCampusOptions } from '../../shared/components/campus-filter/load-campus-options';
import { requestedCampusId } from '../../shared/components/campus-filter/requested-campus';
import { ConfirmationService } from '../../shared/components/confirm-dialog/confirmation.service';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { ToastService } from '../../shared/services/toast.service';
import { sendFeeChange } from './fee-change';
import {
  AccessRight,
  CampusesClient,
  ClassLevel,
  CloneFeeSchedulesCommand,
  FeeHeadDto,
  FeeHeadsClient,
  FeeScheduleDto,
  FeeSchedulesClient,
  ModuleCode,
} from '../../web-api-client';
import { gradeBreakdown, nextAcademicYear } from './fee-schedules.logic';
import { taxClassificationLabel } from './fee-heads.logic';
import { CreateFabComponent } from '../../shared/components/create-fab/create-fab.component';

/**
 * Fee schedules of a campus (EDP-39): the amount of each fee head for each grade and year, with the
 * breakdown of one grade. Setting and editing an amount have their own page.
 */
@Component({
  selector: 'app-fee-schedules-page',
  imports: [MatTableModule, MatButtonModule, MatCardModule, MatFormFieldModule, MatSelectModule, RouterLink, AppIconComponent, DataTableComponent, EmptyStateComponent,
    CreateFabComponent,],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './fee-schedules.page.html',
  styleUrl: './fee-schedules.page.css',
})
export class FeeSchedulesPage {
  protected readonly fabModule = ModuleCode.Fees;
  private readonly schedules = inject(FeeSchedulesClient);
  private readonly feeHeads = inject(FeeHeadsClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly rights = inject(RightsService);
  private readonly confirmation = inject(ConfirmationService);
  private readonly toast = inject(ToastService);

  readonly campuses = signal<readonly CampusOption[]>([]);
  readonly campusId = signal<string | null>(null);
  /** What the user may do on this campus; the server checks it again. */
  protected readonly canAdd = computed(() => this.rights.can(ModuleCode.Fees, AccessRight.Create, this.campusId() ?? undefined));
  protected readonly canEdit = computed(() => this.rights.can(ModuleCode.Fees, AccessRight.Edit, this.campusId() ?? undefined));
  readonly heads = signal<readonly FeeHeadDto[]>([]);
  readonly rows = signal<readonly FeeScheduleDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly cloning = signal(false);

  /** The grade whose breakdown is open below the table (EDP-39): one campus, one year, one grade. */
  readonly selectedGrade = signal<{ campusId: string; academicYear: string; level: ClassLevel } | null>(null);
  protected readonly breakdown = computed(() => {
    const grade = this.selectedGrade();
    if (grade === null) {
      return null;
    }

    const schedules = (this.rows() ?? []).filter((s) => s.campusId === grade.campusId && s.academicYear === grade.academicYear && s.level === grade.level);
    return gradeBreakdown(schedules, this.heads());
  });
  protected readonly taxLabel = taxClassificationLabel;

  /** Opens the breakdown of the grade a schedule belongs to (EDP-39). */
  protected openGrade(row: FeeScheduleDto): void {
    this.selectedGrade.set({ campusId: row.campusId, academicYear: row.academicYear, level: row.level });
  }

  protected closeGrade(): void {
    this.selectedGrade.set(null);
  }

  /** The filters above the table (EDP-39): null means all. Applied to the schedules already loaded for the campus. */
  readonly yearFilter = signal<string | null>(null);

  /** The academic years the loaded schedules use, for the year filter. */
  protected readonly years = computed(() => [...new Set((this.rows() ?? []).map((s) => s.academicYear))].sort((a, b) => a.localeCompare(b)));

  protected readonly visibleRows = computed(() => {
    const year = this.yearFilter();
    return (this.rows() ?? []).filter((s) => year === null || s.academicYear === year);
  });

  private readonly actionsCell = viewChild.required<TemplateRef<DataTableCellContext<FeeScheduleDto>>>('actionsCell');

  /** Shows a campus's name in place of the id the schedule carries (EDP-39). */
  protected campusName(campusId: string): string {
    return this.campuses().find((c) => c.id === campusId)?.name ?? campusId;
  }

  protected readonly columns = computed<DataTableColumn<FeeScheduleDto>[]>(() => [
    { key: 'campus', header: $localize`:@@fees.schedule.colCampus:Campus`, valueFn: (s) => this.campusName(s.campusId), sortable: true },
    { key: 'year', header: $localize`:@@fees.schedule.colYear:Year`, valueFn: (s) => s.academicYear, sortable: true },
    { key: 'grade', filter: true, header: $localize`:@@fees.schedule.colGrade:Grade`, valueFn: (s) => s.level, sortable: true },
    { key: 'head', filter: true, header: $localize`:@@fees.schedule.colHead:Fee head`, valueFn: (s) => s.feeHeadCode, sortable: true },
    { key: 'amount', header: $localize`:@@fees.schedule.colAmount:Amount`, valueFn: (s) => `${s.currencyCode} ${s.amount.toFixed(s.currencyDecimals)}`, sortable: true },
    { key: 'due', header: $localize`:@@fees.schedule.colDue:Due day`, valueFn: (s) => String(s.dueDay) },
    { key: 'lateFine', header: $localize`:@@fees.schedule.colLateFine:Late fine / cap`, valueFn: (s) => `${s.lateFeePerDay.toFixed(s.currencyDecimals)} / ${s.lateFeeCap.toFixed(s.currencyDecimals)}` },
    { key: 'sibling', header: $localize`:@@fees.schedule.colSibling:Sibling discount`, valueFn: (s) => `${s.siblingDiscountPercent}%` },
    { key: 'actions', header: $localize`:@@fees.schedule.colActions:Actions`, sortable: false, cell: this.actionsCell() },
  ]);

  constructor() {
    this.feeHeads.getFeeHeads().subscribe({
      next: (list) => this.heads.set(list.filter((h) => h.isActive)),
      error: () => this.heads.set([]),
    });
    loadCampusOptions(this.campusesClient, this.campuses, (id) => this.selectCampus(id), requestedCampusId());
  }

  selectCampus(id: string): void {
    this.campusId.set(id);
    this.rows.set(null);
    this.load();
  }

  protected load(): void {
    const campus = this.campusId();
    if (campus === null) {
      return;
    }

    this.loadError.set(null);
    this.schedules.getFeeSchedules(campus, undefined).subscribe({
      next: (list) => this.rows.set(list),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  protected editLabel(row: FeeScheduleDto): string {
    return $localize`:@@fees.schedule.editLabel:Edit ${row.feeHeadCode}:feeHead:, ${row.level}:grade:, ${row.academicYear}:year:`;
  }

  /**
   * Copies this campus's schedules of the selected year to the next year. Schedules already there are kept (EDP-39). A
   * schedule cannot be deleted, so the copy is asked about first.
   */
  protected cloneToNextYear(): void {
    const campus = this.campusId();
    const from = this.yearFilter();
    const to = from === null ? null : nextAcademicYear(from);
    if (campus === null || from === null || to === null) {
      return;
    }

    this.confirmation
      .ask({
        kind: 'question',
        title: $localize`:@@fees.schedule.cloneTitle:Copy the fee schedules?`,
        item: this.campusName(campus),
        message: $localize`:@@fees.schedule.cloneMessage:The schedules of ${from}:from: are copied to ${to}:to:. Schedules already there are kept. A schedule cannot be deleted, only edited.`,
        confirmLabel: $localize`:@@fees.schedule.cloneNextYear:Clone to next year`,
      })
      .subscribe((confirmed) => {
        if (confirmed) {
          this.clone(campus, from, to);
        }
      });
  }

  private clone(campusId: string, fromAcademicYear: string, toAcademicYear: string): void {
    sendFeeChange(
      this.schedules.cloneFeeSchedules(new CloneFeeSchedulesCommand({ campusId, fromAcademicYear, toAcademicYear })),
      this.cloning,
      this.toast,
      $localize`:@@fees.schedule.cloned:The fee schedules are copied to the next year.`,
      () => {
        this.yearFilter.set(toAcademicYear);
        this.load();
      },
    );
  }
}
