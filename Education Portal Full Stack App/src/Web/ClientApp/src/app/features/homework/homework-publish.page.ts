import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { firstValueFrom } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormPageComponent } from '../../shared/components/entity-form/form-page.component';
import { FormSectionComponent } from '../../shared/components/entity-form/form-section.component';
import { HasUnsavedChanges } from '../../shared/components/entity-form/unsaved-changes.guard';
import { BreadcrumbItem } from '../../shared/models/navigation.models';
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

/** Publishes homework to a course, with its worksheets (EDP-61). Six fields and files, so it is a page and not a dialog (ADR-024). */
@Component({
  selector: 'app-homework-publish-page',
  imports: [ReactiveFormsModule, MatButtonModule, MatFormFieldModule, MatInputModule, MatSelectModule, FormPageComponent, FormSectionComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './homework-publish.page.html',
})
export class HomeworkPublishPage implements HasUnsavedChanges {
  protected readonly lookups = inject(AcademicsLookups);
  private readonly assignments = inject(AssignmentsClient);
  private readonly worksheetFiles = inject(WorksheetApi);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly breadcrumbs: readonly BreadcrumbItem[] = [
    { label: $localize`:@@homework.title:Homework`, route: '/homework' },
    { label: $localize`:@@homework.publishHeading:Publish homework` },
  ];
  protected readonly titleMax = HOMEWORK_TITLE_MAX_LENGTH;
  protected readonly instructionsMax = HOMEWORK_INSTRUCTIONS_MAX_LENGTH;
  protected readonly submissionModes = [AssignmentSubmissionMode.DigitalUpload, AssignmentSubmissionMode.PhysicalNotebook];
  protected readonly modeLabel = homeworkModeLabel;
  protected readonly worksheetAccept = HOMEWORK_FILE_ACCEPT;

  protected readonly form = inject(FormBuilder).nonNullable.group({
    // Opened from a course's homework (courseId=...): that course is chosen (EDP-63).
    courseId: [inject(ActivatedRoute).snapshot.queryParamMap.get('courseId') ?? '', Validators.required],
    title: ['', [Validators.required, Validators.maxLength(HOMEWORK_TITLE_MAX_LENGTH)]],
    instructions: ['', Validators.maxLength(HOMEWORK_INSTRUCTIONS_MAX_LENGTH)],
    dueAt: ['', [Validators.required, dueAfterNowValidator()]],
    submissionMode: [AssignmentSubmissionMode.DigitalUpload, Validators.required],
    maxMarks: [null as number | null, Validators.min(0.01)],
  });

  protected readonly errors = signal<readonly string[]>([]);
  /** True while the homework is published or its files are attached. */
  protected readonly busy = signal(false);
  /** Files chosen in the publish form, attached to the homework once it is published (EDP-61). */
  protected readonly publishFiles = signal<readonly File[]>([]);
  /** The homework that is published but still waits for some of its files; a retry attaches the rest without publishing again. */
  protected readonly pendingAttachmentsOf = signal<string | null>(null);
  protected readonly publishFilesError = signal<string | null>(null);

  constructor() {
    this.lookups.loadCourses();
    this.lookups.loadOfferings();
  }

  hasUnsavedChanges(): boolean {
    return this.form.dirty;
  }

  /** Shows the homework of the course. One that is published already is opened there, so its files can still be attached. */
  protected back(): void {
    this.showHomework(this.pendingAttachmentsOf());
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
    this.form.markAsDirty();
  }

  /** Attaches the files still waiting, one after another. A failed file stops the run and keeps the rest for a retry (EDP-61). */
  private async attachPendingFiles(assignmentId: string): Promise<void> {
    this.busy.set(true);
    this.publishFilesError.set(null);
    while (this.publishFiles().length > 0) {
      const [file] = this.publishFiles();
      try {
        await firstValueFrom(this.worksheetFiles.upload(assignmentId, file));
        this.publishFiles.update((files) => files.slice(1));
      } catch (error: unknown) {
        this.busy.set(false);
        this.publishFilesError.set(problemMessages(error)[0]);
        return;
      }
    }
    this.toast.success($localize`:@@homework.publishedWithFiles:Homework published with its worksheets.`);
    this.showHomework(assignmentId);
  }

  protected retryAttach(): void {
    const waiting = this.pendingAttachmentsOf();
    if (waiting) void this.attachPendingFiles(waiting);
  }

  protected publish(): void {
    if (this.busy()) return;
    if (this.pendingAttachmentsOf()) {
      this.retryAttach();
      return;
    }
    if (!readyToSave(this.form, this.host)) return;
    const value = this.form.getRawValue();
    const campusId = campusForCourse(this.lookups.courses(), this.lookups.offerings(), value.courseId);
    if (!campusId) {
      this.fail([$localize`:@@homework.noCampus:This course's class is not on a campus, so homework cannot be published to it.`]);
      return;
    }
    this.busy.set(true);
    this.errors.set([]);
    this.assignments.publishAssignment(buildPublishCommand({ ...value, campusId }, new Date())).subscribe({
      next: (id) => {
        // Published: nothing typed can be lost any more, and nothing here changes it.
        this.form.markAsPristine();
        this.form.disable();
        if (this.publishFiles().length > 0) {
          this.pendingAttachmentsOf.set(id);
          void this.attachPendingFiles(id);
          return;
        }
        this.toast.success($localize`:@@homework.published:Homework published.`);
        this.showHomework(id);
      },
      error: (error: unknown) => this.fail(problemMessages(error)),
    });
  }

  private fail(messages: readonly string[]): void {
    this.busy.set(false);
    this.errors.set(messages);
    this.host.scrollIntoView?.({ block: 'start' });
  }

  /** Opens the homework list of the course, with one homework opened when an id is given. */
  private showHomework(open: string | null): void {
    void this.router.navigate(['/homework'], { queryParams: { courseId: this.form.getRawValue().courseId || null, open } });
  }
}
