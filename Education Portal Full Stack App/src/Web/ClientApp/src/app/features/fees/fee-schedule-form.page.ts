import { ChangeDetectionStrategy, Component, computed, ElementRef, inject, signal } from '@angular/core';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { ActivatedRoute, Router } from '@angular/router';
import { Observable } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormPageComponent } from '../../shared/components/entity-form/form-page.component';
import { FormSectionComponent } from '../../shared/components/entity-form/form-section.component';
import { HasUnsavedChanges } from '../../shared/components/entity-form/unsaved-changes.guard';
import { BreadcrumbItem } from '../../shared/models/navigation.models';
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
  fitsCurrency,
} from './fee-schedules.logic';

/**
 * Sets the amount of a fee head for a grade and year on a campus, or changes one (EDP-39). Nine fields, so it is a page
 * (ADR-024). The campus, year, grade and fee head of a schedule never change, and an edit affects future billing runs only.
 * The server checks every rule again.
 */
@Component({
  selector: 'app-fee-schedule-form-page',
  imports: [ReactiveFormsModule, MatFormFieldModule, MatInputModule, MatSelectModule, FormPageComponent, FormSectionComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './fee-schedule-form.page.html',
})
export class FeeScheduleFormPage implements HasUnsavedChanges {
  private readonly schedules = inject(FeeSchedulesClient);
  private readonly feeHeads = inject(FeeHeadsClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly route = inject(ActivatedRoute).snapshot;

  /** The schedule to edit, or null to set a new one. */
  protected readonly id = this.route.paramMap.get('scheduleId');
  protected readonly heading = this.id ? $localize`:@@fees.schedule.editHeading:Edit the fee amount` : $localize`:@@fees.schedule.addHeading:Set a fee schedule`;
  protected readonly breadcrumbs: readonly BreadcrumbItem[] = [
    { label: $localize`:@@fees.schedule.listHeading:Fee schedules`, route: '/fees/schedules' },
    { label: this.heading },
  ];
  protected readonly levelOptions = Object.values(ClassLevel);
  protected readonly maxAcademicYear = FEE_SCHEDULE_ACADEMIC_YEAR_MAX_LENGTH;
  protected readonly minDueDay = FEE_SCHEDULE_MIN_DUE_DAY;
  protected readonly maxDueDay = FEE_SCHEDULE_MAX_DUE_DAY;
  protected readonly maxPercent = FEE_SCHEDULE_MAX_PERCENT;

  protected readonly schedule = signal<FeeScheduleDto | null>(null);
  protected readonly campuses = signal<readonly CampusOption[]>([]);
  private readonly allHeads = signal<readonly FeeHeadDto[]>([]);
  /** The active fee heads, and the one of the schedule being edited even when it is no longer active. */
  protected readonly heads = computed(() => this.allHeads().filter((head) => head.isActive || head.id === this.schedule()?.feeHeadId));
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  /** The decimals of the school's currency, which its schedules name; null until one is known. */
  private currencyDecimals: number | null = null;

  protected readonly form = inject(FormBuilder).nonNullable.group({
    campusId: ['', Validators.required],
    academicYear: ['', [Validators.required, Validators.maxLength(FEE_SCHEDULE_ACADEMIC_YEAR_MAX_LENGTH)]],
    level: [ClassLevel.Class1 as ClassLevel, Validators.required],
    feeHeadId: ['', Validators.required],
    amount: [0, [Validators.required, Validators.min(0), (control: AbstractControl) => this.tooPrecise(control)]],
    dueDay: [FEE_SCHEDULE_MIN_DUE_DAY, [Validators.required, Validators.min(FEE_SCHEDULE_MIN_DUE_DAY), Validators.max(FEE_SCHEDULE_MAX_DUE_DAY)]],
    lateFeePerDay: [0, [Validators.required, Validators.min(0), (control: AbstractControl) => this.tooPrecise(control)]],
    lateFeeCap: [0, [Validators.required, Validators.min(0), (control: AbstractControl) => this.tooPrecise(control)]],
    siblingDiscountPercent: [0, [Validators.required, Validators.min(0), Validators.max(FEE_SCHEDULE_MAX_PERCENT)]],
  });

  constructor() {
    this.campusesClient.getCampuses().subscribe({
      next: (list) => this.campuses.set(list.map((campus) => ({ id: campus.id, name: campus.name }))),
      error: (error: unknown) => this.errors.set(problemMessages(error)),
    });
    this.feeHeads.getFeeHeads().subscribe({
      next: (list) => this.allHeads.set(list),
      error: (error: unknown) => this.errors.set(problemMessages(error)),
    });
    const { campusId, academicYear, level, feeHeadId } = this.form.controls;
    if (this.id) {
      [campusId, academicYear, level, feeHeadId].forEach((control) => control.disable());
    } else {
      campusId.setValue(this.route.queryParamMap.get('campusId') ?? '');
    }
    this.loadSchedules();
  }

  hasUnsavedChanges(): boolean {
    return this.form.dirty;
  }

  protected back(): void {
    void this.router.navigate(['/fees/schedules'], { queryParams: { campusId: this.form.getRawValue().campusId || null } });
  }

  protected save(): void {
    if (this.busy() || (this.id !== null && this.schedule() === null) || !readyToSave(this.form, this.host)) {
      return;
    }
    const { campusId, academicYear, level, feeHeadId, ...amounts } = this.form.getRawValue();
    if (this.id) {
      this.send(
        this.schedules.updateFeeSchedule(this.id, new UpdateFeeScheduleCommand({ scheduleId: this.id, ...amounts })),
        $localize`:@@fees.schedule.updated:The fee schedule is saved.`,
      );
    } else {
      this.send(
        this.schedules.createFeeSchedule(new CreateFeeScheduleCommand({ campusId, academicYear, level, feeHeadId, ...amounts })),
        $localize`:@@fees.schedule.added:The fee schedule is saved.`,
      );
    }
  }

  private send(request: Observable<unknown>, done: string): void {
    this.busy.set(true);
    this.errors.set([]);
    request.subscribe({
      next: () => {
        this.form.markAsPristine();
        this.toast.success(done);
        this.back();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
        this.host.scrollIntoView?.({ block: 'start' });
      },
    });
  }

  /** The API has no single schedule to read, so the one to edit is found in the list, which also names the currency. */
  private loadSchedules(): void {
    this.schedules.getFeeSchedules(undefined, undefined).subscribe({
      next: (list) => {
        this.currencyDecimals = list[0]?.currencyDecimals ?? null;
        const { amount, lateFeePerDay, lateFeeCap } = this.form.controls;
        [amount, lateFeePerDay, lateFeeCap].forEach((control) => control.updateValueAndValidity());
        if (this.id) {
          this.show(list.find((item) => item.id === this.id));
        }
      },
      error: (error: unknown) => this.errors.set(problemMessages(error)),
    });
  }

  private show(schedule: FeeScheduleDto | undefined): void {
    if (!schedule) {
      this.errors.set([$localize`:@@fees.schedule.notFound:This fee schedule was not found.`]);
      return;
    }
    this.schedule.set(schedule);
    this.form.reset({
      campusId: schedule.campusId,
      academicYear: schedule.academicYear,
      level: schedule.level,
      feeHeadId: schedule.feeHeadId,
      amount: schedule.amount,
      dueDay: schedule.dueDay,
      lateFeePerDay: schedule.lateFeePerDay,
      lateFeeCap: schedule.lateFeeCap,
      siblingDiscountPercent: schedule.siblingDiscountPercent,
    });
  }

  /** The server's rule: no more decimals than the school's currency. */
  private tooPrecise(control: AbstractControl): ValidationErrors | null {
    return fitsCurrency(control.value, this.currencyDecimals ?? null) ? null : { decimals: true };
  }
}
