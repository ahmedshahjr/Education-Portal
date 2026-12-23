import { ChangeDetectionStrategy, Component, computed, inject, signal, TemplateRef, viewChild } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { loadCampusOptions } from '../../shared/components/campus-filter/load-campus-options';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { ToastService } from '../../shared/services/toast.service';
import {
  CampusesClient,
  ClassLevel,
  CreateFeeScheduleCommand,
  FeeHeadDto,
  FeeHeadsClient,
  FeeScheduleDto,
  FeeSchedulesClient,
  UpdateFeeScheduleCommand,
} from '../../web-api-client';
import {
  FEE_SCHEDULE_ACADEMIC_YEAR_MAX_LENGTH,
  FEE_SCHEDULE_MAX_DUE_DAY,
  FEE_SCHEDULE_MAX_PERCENT,
  FEE_SCHEDULE_MIN_DUE_DAY,
} from './fee-schedules.logic';

/**
 * Fee schedules of a campus (EDP-39): the amount of each fee head for each grade and year, and a form that sets one. The
 * server checks every rule again; the form mirrors its limits first.
 */
@Component({
  selector: 'app-fee-schedules-page',
  imports: [ReactiveFormsModule, MatButtonModule, MatCardModule, MatFormFieldModule, MatInputModule, MatSelectModule, DataTableComponent, EmptyStateComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './fee-schedules.page.html',
  styleUrl: './fee-schedules.page.css',
})
export class FeeSchedulesPage {
  private readonly schedules = inject(FeeSchedulesClient);
  private readonly feeHeads = inject(FeeHeadsClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly formBuilder = inject(FormBuilder);
  private readonly toast = inject(ToastService);

  readonly campuses = signal<readonly CampusOption[]>([]);
  readonly campusId = signal<string | null>(null);
  readonly heads = signal<readonly FeeHeadDto[]>([]);
  readonly rows = signal<readonly FeeScheduleDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly saving = signal(false);

  /** The filters above the table (EDP-39): null means all. Applied to the schedules already loaded for the campus. */
  readonly yearFilter = signal<string | null>(null);
  readonly gradeFilter = signal<ClassLevel | null>(null);

  /** The schedule being edited, if any. Its fee head, year and grade never change; only the amounts and due day do. */
  protected readonly editing = signal<FeeScheduleDto | null>(null);

  /** The academic years the loaded schedules use, for the year filter. */
  protected readonly years = computed(() => [...new Set((this.rows() ?? []).map((s) => s.academicYear))].sort());

  protected readonly visibleRows = computed(() => {
    const year = this.yearFilter();
    const grade = this.gradeFilter();
    return (this.rows() ?? []).filter((s) => (year === null || s.academicYear === year) && (grade === null || s.level === grade));
  });

  private readonly actionsCell = viewChild.required<TemplateRef<DataTableCellContext<FeeScheduleDto>>>('actionsCell');

  protected readonly columns = computed<DataTableColumn<FeeScheduleDto>[]>(() => [
    { key: 'year', header: $localize`:@@fees.schedule.colYear:Year`, valueFn: (s) => s.academicYear, sortable: true },
    { key: 'grade', header: $localize`:@@fees.schedule.colGrade:Grade`, valueFn: (s) => s.level, sortable: true },
    { key: 'head', header: $localize`:@@fees.schedule.colHead:Fee head`, valueFn: (s) => s.feeHeadCode, sortable: true },
    { key: 'amount', header: $localize`:@@fees.schedule.colAmount:Amount`, valueFn: (s) => `${s.currencyCode} ${s.amount.toFixed(2)}`, sortable: true },
    { key: 'due', header: $localize`:@@fees.schedule.colDue:Due day`, valueFn: (s) => String(s.dueDay) },
    { key: 'lateFine', header: $localize`:@@fees.schedule.colLateFine:Late fine / cap`, valueFn: (s) => `${s.lateFeePerDay.toFixed(2)} / ${s.lateFeeCap.toFixed(2)}` },
    { key: 'sibling', header: $localize`:@@fees.schedule.colSibling:Sibling discount`, valueFn: (s) => `${s.siblingDiscountPercent}%` },
    { key: 'actions', header: $localize`:@@fees.schedule.colActions:Actions`, sortable: false, cell: this.actionsCell() },
  ]);

  /** The form that edits the amounts of the schedule being edited. Its limits are the server's. */
  readonly editForm = this.formBuilder.nonNullable.group({
    amount: [0, [Validators.required, Validators.min(0)]],
    dueDay: [FEE_SCHEDULE_MIN_DUE_DAY, [Validators.required, Validators.min(FEE_SCHEDULE_MIN_DUE_DAY), Validators.max(FEE_SCHEDULE_MAX_DUE_DAY)]],
    lateFeePerDay: [0, [Validators.required, Validators.min(0)]],
    lateFeeCap: [0, [Validators.required, Validators.min(0)]],
    siblingDiscountPercent: [0, [Validators.required, Validators.min(0), Validators.max(FEE_SCHEDULE_MAX_PERCENT)]],
  });

  /** The form that sets a fee schedule. Its limits are the server's. */
  readonly form = this.formBuilder.nonNullable.group({
    academicYear: ['', [Validators.required, Validators.maxLength(FEE_SCHEDULE_ACADEMIC_YEAR_MAX_LENGTH)]],
    level: [ClassLevel.Class1 as ClassLevel, Validators.required],
    feeHeadId: ['', Validators.required],
    amount: [0, [Validators.required, Validators.min(0)]],
    dueDay: [FEE_SCHEDULE_MIN_DUE_DAY, [Validators.required, Validators.min(FEE_SCHEDULE_MIN_DUE_DAY), Validators.max(FEE_SCHEDULE_MAX_DUE_DAY)]],
    lateFeePerDay: [0, [Validators.required, Validators.min(0)]],
    lateFeeCap: [0, [Validators.required, Validators.min(0)]],
    siblingDiscountPercent: [0, [Validators.required, Validators.min(0), Validators.max(FEE_SCHEDULE_MAX_PERCENT)]],
  });

  protected readonly levelOptions = Object.values(ClassLevel);
  protected readonly maxAcademicYear = FEE_SCHEDULE_ACADEMIC_YEAR_MAX_LENGTH;
  protected readonly minDueDay = FEE_SCHEDULE_MIN_DUE_DAY;
  protected readonly maxDueDay = FEE_SCHEDULE_MAX_DUE_DAY;
  protected readonly maxPercent = FEE_SCHEDULE_MAX_PERCENT;

  constructor() {
    this.feeHeads.getFeeHeads().subscribe({
      next: (list) => this.heads.set(list.filter((h) => h.isActive)),
      error: () => this.heads.set([]),
    });
    loadCampusOptions(this.campusesClient, this.campuses, (id) => this.selectCampus(id));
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

  protected startEdit(row: FeeScheduleDto): void {
    this.editing.set(row);
    this.editForm.reset({
      amount: row.amount,
      dueDay: row.dueDay,
      lateFeePerDay: row.lateFeePerDay,
      lateFeeCap: row.lateFeeCap,
      siblingDiscountPercent: row.siblingDiscountPercent,
    });
  }

  protected cancelEdit(): void {
    this.editing.set(null);
  }

  /** Saves the amounts of the schedule being edited. It affects future billing runs only (EDP-39). */
  protected saveEdit(): void {
    const row = this.editing();
    if (row === null || this.editForm.invalid) {
      this.editForm.markAllAsTouched();
      return;
    }

    const value = this.editForm.getRawValue();
    this.saving.set(true);
    this.schedules
      .updateFeeSchedule(
        row.id,
        new UpdateFeeScheduleCommand({
          scheduleId: row.id,
          amount: value.amount,
          dueDay: value.dueDay,
          lateFeePerDay: value.lateFeePerDay,
          lateFeeCap: value.lateFeeCap,
          siblingDiscountPercent: value.siblingDiscountPercent,
        }),
      )
      .subscribe({
        next: () => {
          this.saving.set(false);
          this.editing.set(null);
          this.toast.success($localize`:@@fees.schedule.updated:The fee schedule is saved.`);
          this.load();
        },
        error: (error: unknown) => {
          this.saving.set(false);
          this.toast.error(error);
        },
      });
  }

  add(): void {
    const campus = this.campusId();
    if (campus === null || this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    this.saving.set(true);
    this.schedules
      .createFeeSchedule(
        new CreateFeeScheduleCommand({
          campusId: campus,
          academicYear: value.academicYear,
          level: value.level,
          feeHeadId: value.feeHeadId,
          amount: value.amount,
          dueDay: value.dueDay,
          lateFeePerDay: value.lateFeePerDay,
          lateFeeCap: value.lateFeeCap,
          siblingDiscountPercent: value.siblingDiscountPercent,
        }),
      )
      .subscribe({
        next: () => {
          this.saving.set(false);
          this.form.patchValue({ amount: 0, lateFeePerDay: 0, lateFeeCap: 0, siblingDiscountPercent: 0 });
          this.toast.success($localize`:@@fees.schedule.added:The fee schedule is saved.`);
          this.load();
        },
        error: (error: unknown) => {
          this.saving.set(false);
          this.toast.error(error);
        },
      });
  }
}
