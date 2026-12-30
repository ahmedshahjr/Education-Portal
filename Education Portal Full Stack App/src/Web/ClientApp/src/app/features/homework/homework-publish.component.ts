import { ChangeDetectionStrategy, Component, inject, OnInit, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, FormGroupDirective, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { firstValueFrom } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { ToastService } from '../../shared/services/toast.service';
import { AssignmentsClient, AssignmentSubmissionMode } from '../../web-api-client';
import { AcademicsLookups } from '../academics/academics-lookups.service';
import { HOMEWORK_FILE_ACCEPT, HOMEWORK_FILE_MAX_COUNT, homeworkFileProblem } from '../student-homework/homework-file.rules';
import {
  buildPublishCommand,
  campusForCourse,
  dueAfterNowValidator,
  HOMEWORK_INSTRUCTIONS_MAX_LENGTH,
  HOMEWORK_TITLE_MAX_LENGTH,
} from './homework-assignments.logic';
import { homeworkModeLabel } from './homework-mode-label';
import { WorksheetApi } from './worksheet.api';
import { worksheetProblemMessage } from './worksheet-problem-message';

/** Publishes homework to a course, with its worksheets (EDP-61). */
@Component({
  selector: 'app-homework-publish',
  imports: [ReactiveFormsModule, MatButtonModule, MatCardModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './homework-publish.component.html',
  styleUrls: ['../academics/academics.css', './homework-assignments.page.css'],
})
export class HomeworkPublishComponent implements OnInit {
  protected readonly lookups = inject(AcademicsLookups);
  private readonly assignments = inject(AssignmentsClient);
  private readonly worksheetFiles = inject(WorksheetApi);
  private readonly toast = inject(ToastService);
  private readonly route = inject(ActivatedRoute);

  /** The course chosen in the form, so its homework can be listed. */
  readonly courseChosen = output<string>();
  /** A homework was published. */
  readonly published = output<{ courseId: string; id: string }>();

  protected readonly titleMax = HOMEWORK_TITLE_MAX_LENGTH;
  protected readonly instructionsMax = HOMEWORK_INSTRUCTIONS_MAX_LENGTH;
  protected readonly submissionModes = [AssignmentSubmissionMode.DigitalUpload, AssignmentSubmissionMode.PhysicalNotebook];
  protected readonly modeLabel = homeworkModeLabel;
  protected readonly worksheetAccept = HOMEWORK_FILE_ACCEPT;

  protected readonly form = inject(FormBuilder).group({
    courseId: ['', Validators.required],
    title: ['', [Validators.required, Validators.maxLength(HOMEWORK_TITLE_MAX_LENGTH)]],
    instructions: ['', Validators.maxLength(HOMEWORK_INSTRUCTIONS_MAX_LENGTH)],
    dueAt: ['', [Validators.required, dueAfterNowValidator()]],
    submissionMode: [AssignmentSubmissionMode.DigitalUpload, Validators.required],
    maxMarks: [null as number | null, Validators.min(0.01)],
  });

  protected readonly formError = signal<string | null>(null);
  protected readonly busy = signal(false);
  protected readonly attachingWorksheet = signal(false);
  /** Files chosen in the publish form, attached to the homework once it is published (EDP-61). */
  protected readonly publishFiles = signal<readonly File[]>([]);
  /** The homework that is published but still waits for some of its files; a retry attaches the rest without publishing again. */
  protected readonly pendingAttachmentsOf = signal<string | null>(null);
  protected readonly publishFilesError = signal<string | null>(null);

  constructor() {
    this.lookups.loadCourses();
    this.lookups.loadOfferings();
    this.form.controls.courseId.valueChanges.pipe(takeUntilDestroyed()).subscribe((courseId) => this.courseChosen.emit(courseId ?? ''));
  }

  /** Opened from a lesson on My Teaching Day (courseId=...): the lesson's course is chosen (EDP-63). */
  ngOnInit(): void {
    const linkedCourse = this.route.snapshot.queryParamMap.get('courseId');
    if (linkedCourse) {
      this.form.controls.courseId.setValue(linkedCourse);
    }
  }

  /** Keeps the files the teacher picks for the publish form, up to the limit; each one is checked before the homework is published. */
  protected async choosePublishFiles(event: Event): Promise<void> {
    const input = event.target as HTMLInputElement;
    const picked = Array.from(input.files ?? []);
    input.value = '';
    this.publishFilesError.set(null);
    if (picked.length > HOMEWORK_FILE_MAX_COUNT) {
      this.publishFilesError.set($localize`:@@homework.worksheetLimit:A homework takes at most three worksheets.`);
      return;
    }
    for (const file of picked) {
      const problem = await homeworkFileProblem(file);
      if (problem) {
        this.publishFilesError.set(worksheetProblemMessage(problem));
        return;
      }
    }
    this.publishFiles.set(picked);
  }

  /** Attaches the files still waiting, one after another. A failed file stops the run and keeps the rest for a retry (EDP-61). */
  protected async attachPendingFiles(assignmentId: string): Promise<void> {
    this.attachingWorksheet.set(true);
    while (this.publishFiles().length > 0) {
      const [file] = this.publishFiles();
      try {
        await firstValueFrom(this.worksheetFiles.upload(assignmentId, file));
        this.publishFiles.update((files) => files.slice(1));
      } catch (error: unknown) {
        this.attachingWorksheet.set(false);
        this.publishFilesError.set(problemMessages(error)[0]);
        return;
      }
    }
    this.attachingWorksheet.set(false);
    this.pendingAttachmentsOf.set(null);
    this.toast.success($localize`:@@homework.publishedWithFiles:Homework published with its worksheets.`);
  }

  protected retryAttach(): void {
    const waiting = this.pendingAttachmentsOf();
    if (waiting) void this.attachPendingFiles(waiting);
  }

  protected publish(formDirective?: FormGroupDirective): void {
    if (this.pendingAttachmentsOf()) {
      this.retryAttach();
      return;
    }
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
      next: (id) => {
        this.busy.set(false);
        // A reset, not a patch: the form also forgets it was submitted, so the emptied fields show no "required" errors.
        const next = { courseId: value.courseId, submissionMode: value.submissionMode, title: '', instructions: '', dueAt: '', maxMarks: null };
        if (formDirective) formDirective.resetForm(next);
        else this.form.reset(next);
        this.published.emit({ courseId: value.courseId!, id });
        if (this.publishFiles().length > 0) {
          this.pendingAttachmentsOf.set(id);
          void this.attachPendingFiles(id);
          return;
        }
        this.toast.success($localize`:@@homework.published:Homework published.`);
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.formError.set(problemMessages(error)[0]);
      },
    });
  }
}
