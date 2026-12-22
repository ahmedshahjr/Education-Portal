import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { ToastService } from '../../shared/services/toast.service';
import { AssignmentDto, AssignmentsClient, AssignmentSubmissionMode } from '../../web-api-client';
import { AcademicsLookups } from '../academics/academics-lookups.service';
import {
  buildPublishCommand,
  campusForCourse,
  dueAfterNowValidator,
  HOMEWORK_INSTRUCTIONS_MAX_LENGTH,
  HOMEWORK_TITLE_MAX_LENGTH,
} from './homework-assignments.logic';

/**
 * The teacher's homework screen (EDP-61): publish an assignment to a course and see the homework already published to it.
 * The server checks the course belongs to the signed-in teacher (or an administrator) and the campus, and refuses a due date
 * before the publish time; the form shows the same rules first. Grading is not on this screen yet.
 */
@Component({
  selector: 'app-homework-assignments-page',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    DataTableComponent,
    PageHeaderComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './homework-assignments.page.html',
  styleUrl: '../academics/academics.css',
})
export class HomeworkAssignmentsPage {
  private readonly assignments = inject(AssignmentsClient);
  private readonly toast = inject(ToastService);
  protected readonly lookups = inject(AcademicsLookups);

  protected readonly titleMax = HOMEWORK_TITLE_MAX_LENGTH;
  protected readonly instructionsMax = HOMEWORK_INSTRUCTIONS_MAX_LENGTH;
  protected readonly submissionModes = [AssignmentSubmissionMode.DigitalUpload, AssignmentSubmissionMode.PhysicalNotebook];

  protected readonly form = inject(FormBuilder).group({
    courseId: ['', Validators.required],
    title: ['', [Validators.required, Validators.maxLength(HOMEWORK_TITLE_MAX_LENGTH)]],
    instructions: ['', Validators.maxLength(HOMEWORK_INSTRUCTIONS_MAX_LENGTH)],
    dueAt: ['', [Validators.required, dueAfterNowValidator()]],
    submissionMode: [AssignmentSubmissionMode.DigitalUpload, Validators.required],
    maxMarks: [null as number | null, Validators.min(0.01)],
  });

  /** The homework of the chosen course, or null while it is loading. */
  protected readonly list = signal<readonly AssignmentDto[] | null>(null);
  protected readonly listError = signal<string | null>(null);
  protected readonly formError = signal<string | null>(null);
  protected readonly busy = signal(false);

  protected readonly columns: DataTableColumn<AssignmentDto>[] = [
    { key: 'title', header: $localize`:@@homework.colTitle:Title`, valueFn: (a) => a.title },
    { key: 'dueAt', header: $localize`:@@homework.colDue:Due`, valueFn: (a) => new Date(a.dueAt).toLocaleString() },
    { key: 'mode', header: $localize`:@@homework.colMode:Submission`, valueFn: (a) => this.modeLabel(a.submissionMode) },
    { key: 'maxMarks', header: $localize`:@@homework.colMaxMarks:Max marks`, valueFn: (a) => a.maxMarks ?? '' },
  ];

  constructor() {
    this.lookups.loadCourses();
    this.lookups.loadOfferings();
    this.form.controls.courseId.valueChanges.pipe(takeUntilDestroyed()).subscribe((courseId) => this.loadList(courseId));
  }

  protected modeLabel(mode: AssignmentSubmissionMode): string {
    return mode === AssignmentSubmissionMode.DigitalUpload
      ? $localize`:@@homework.modeDigital:Digital upload`
      : $localize`:@@homework.modePhysical:Physical notebook`;
  }

  protected loadList(courseId: string): void {
    this.list.set(null);
    this.listError.set(null);
    if (!courseId) return;
    this.assignments.getAssignments(courseId).subscribe({
      next: (rows) => this.list.set(rows),
      error: (error: unknown) => this.listError.set(problemMessages(error)[0]),
    });
  }

  protected publish(): void {
    if (this.form.invalid || this.busy()) return;
    const value = this.form.getRawValue();
    const campusId = campusForCourse(this.lookups.courses(), this.lookups.offerings(), value.courseId);
    if (!campusId) {
      this.formError.set($localize`:@@homework.noCampus:This course's class is not on a campus, so homework cannot be published to it.`);
      return;
    }
    this.busy.set(true);
    this.formError.set(null);
    this.assignments.publishAssignment(buildPublishCommand({ ...value, campusId }, new Date())).subscribe({
      next: () => {
        this.busy.set(false);
        this.toast.success($localize`:@@homework.published:Homework published.`);
        this.form.patchValue({ title: '', instructions: '', dueAt: '', maxMarks: null });
        this.loadList(value.courseId);
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.formError.set(problemMessages(error)[0]);
      },
    });
  }
}
