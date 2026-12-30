import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal, TemplateRef, viewChild } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { Observable } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { AppIconComponent } from '../../shared/components/app-icon/app-icon.component';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { fromPickerDate, pickerControl, pickerErrorState, toPickerDate } from '../../shared/date/picker-date';
import { ToastService } from '../../shared/services/toast.service';
import {
  AssignSubstituteCommand,
  CampusDto,
  CampusesClient,
  CancelSubstituteCommand,
  ISubstitutionPeriodDto,
  SubstituteCandidateDto,
  SubstitutesClient,
} from '../../web-api-client';
import { fromApiTime } from '../academic-calendar/academic-calendar.logic';
import { apiDateToKey } from '../data-locks/data-locks.logic';
import { SubstitutesApi } from './substitutes.api';
import { CANCEL_REASON_MAX_LENGTH, keyAfter, localDateFromKey, rangeError, statusLabel } from './substitutes.logic';

/** A lesson as the table shows it. */
interface PeriodRow extends ISubstitutionPeriodDto {
  readonly dateText: string;
  readonly times: string;
  readonly statusText: string;
}

/**
 * Substitute teachers (EDP-60, Timetable module): the lessons of teachers on approved leave, uncovered until a free, eligible
 * teacher covers them for that date. The server checks every rule; the form shows the date range rules before a request.
 */
@Component({
  selector: 'app-substitutes-page',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatCheckboxModule,
    MatDatepickerModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    AppIconComponent,
    DataTableComponent,
    PageHeaderComponent,
  ],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './substitutes.page.html',
  styleUrl: '../academics/academics.css',
})
export class SubstitutesPage implements OnInit {
  private readonly api = inject(SubstitutesApi);
  private readonly client = inject(SubstitutesClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly toast = inject(ToastService);

  protected readonly statusName = statusLabel;
  protected readonly dateKey = apiDateToKey;
  protected readonly reasonMax = CANCEL_REASON_MAX_LENGTH;

  protected readonly periods = signal<readonly ISubstitutionPeriodDto[] | null>(null);
  protected readonly campuses = signal<readonly CampusDto[]>([]);
  protected readonly loadError = signal<string | null>(null);
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  /** The lesson whose candidates are open, or null. */
  protected readonly selected = signal<ISubstitutionPeriodDto | null>(null);
  protected readonly candidates = signal<readonly SubstituteCandidateDto[] | null>(null);
  /** The assignment being cancelled, or null. */
  protected readonly cancelling = signal<ISubstitutionPeriodDto | null>(null);

  protected readonly rows = computed<readonly PeriodRow[]>(() =>
    (this.periods() ?? []).map((period) => ({
      ...period,
      dateText: apiDateToKey(period.date),
      times: `${fromApiTime(period.start)} - ${fromApiTime(period.end)}`,
      statusText: statusLabel(period.status),
    }))
  );

  private readonly actionsCell = viewChild.required<TemplateRef<DataTableCellContext<PeriodRow>>>('actionsCell');

  protected readonly columns = computed<DataTableColumn<PeriodRow>[]>(() => [
    { key: 'date', header: $localize`:@@substitutes.colDate:Date`, valueFn: (r) => r.dateText },
    { key: 'times', header: $localize`:@@substitutes.colTime:Time`, valueFn: (r) => r.times },
    { key: 'campus', header: $localize`:@@substitutes.colCampus:Campus`, valueFn: (r) => r.campusName },
    { key: 'grade', filter: true, header: $localize`:@@substitutes.colGrade:Grade`, valueFn: (r) => r.grade },
    { key: 'course', filter: true, header: $localize`:@@substitutes.colCourse:Course`, valueFn: (r) => r.courseName },
    { key: 'absent', filter: true, header: $localize`:@@substitutes.colAbsent:Absent teacher`, valueFn: (r) => r.absentTeacherName },
    { key: 'substitute', filter: true, header: $localize`:@@substitutes.colSubstitute:Substitute`, valueFn: (r) => r.substituteName ?? '' },
    { key: 'status', filter: true, header: $localize`:@@substitutes.colStatus:Status`, valueFn: (r) => r.statusText },
    { key: 'actions', header: $localize`:@@common.actions:Actions`, sortable: false, align: 'right', cell: this.actionsCell() },
  ]);

  protected readonly toPickerDate = toPickerDate;
  protected readonly fromPickerDate = fromPickerDate;
  protected readonly pickerErrorState = pickerErrorState;
  protected readonly pickerControl = pickerControl;
  protected readonly form = inject(FormBuilder).group({
    from: [keyAfter(0), Validators.required],
    to: [keyAfter(7), Validators.required],
    campusId: [''],
    uncoveredOnly: [true],
  });

  protected readonly reasonControl = inject(FormBuilder).control('', [Validators.required, Validators.maxLength(CANCEL_REASON_MAX_LENGTH)]);

  ngOnInit(): void {
    this.campusesClient.getCampuses().subscribe({ next: (campuses) => this.campuses.set(campuses), error: () => this.campuses.set([]) });
    this.search();
  }

  /** The date range problem to show under the form, or null. Mirrors the server rule. */
  protected rangeProblem(): 'required' | 'order' | 'tooLong' | null {
    const { from, to } = this.form.getRawValue();
    return rangeError(from ?? '', to ?? '');
  }

  protected search(): void {
    if (this.rangeProblem() !== null) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    this.loadError.set(null);
    this.periods.set(null);
    this.api
      .periods(localDateFromKey(value.from ?? ''), localDateFromKey(value.to ?? ''), value.campusId || null, value.uncoveredOnly ?? false)
      .subscribe({
        next: (periods) => this.periods.set(periods),
        error: (error: unknown) => {
          this.periods.set([]);
          this.loadError.set(problemMessages(error)[0]);
        },
      });
  }

  protected openCandidates(lesson: ISubstitutionPeriodDto): void {
    this.cancelling.set(null);
    this.errors.set([]);
    this.selected.set(lesson);
    this.candidates.set(null);
    this.api.candidates(lesson.slotId, lesson.date).subscribe({
      next: (candidates) => this.candidates.set(candidates),
      error: (error: unknown) => {
        this.candidates.set([]);
        this.errors.set(problemMessages(error));
      },
    });
  }

  protected closePanel(): void {
    this.selected.set(null);
    this.cancelling.set(null);
    this.candidates.set(null);
    this.errors.set([]);
  }

  protected assign(candidate: SubstituteCandidateDto): void {
    const lesson = this.selected();
    if (!lesson) {
      return;
    }

    this.run(
      this.client.assign(new AssignSubstituteCommand({ slotId: lesson.slotId, date: localDateFromKey(apiDateToKey(lesson.date)), substituteId: candidate.id })),
      $localize`:@@substitutes.assigned:Substitute assigned.`
    );
  }

  protected startCancel(lesson: ISubstitutionPeriodDto): void {
    this.selected.set(null);
    this.errors.set([]);
    this.reasonControl.reset('');
    this.cancelling.set(lesson);
  }

  protected confirmCancel(): void {
    const lesson = this.cancelling();
    if (!lesson?.assignmentId) {
      return;
    }

    if (this.reasonControl.invalid) {
      this.reasonControl.markAsTouched();
      return;
    }

    this.run(
      this.client.cancel(lesson.assignmentId, new CancelSubstituteCommand({ reason: (this.reasonControl.value ?? '').trim() })),
      $localize`:@@substitutes.cancelled:Substitute cancelled. The lesson is uncovered again.`
    );
  }

  private run(request: Observable<unknown>, success: string): void {
    this.busy.set(true);
    this.errors.set([]);
    request.subscribe({
      next: () => {
        this.busy.set(false);
        this.closePanel();
        this.toast.success(success);
        this.search();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
