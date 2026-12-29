import { DOCUMENT } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { fromPickerDate, toPickerDate } from '../../shared/date/picker-date';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { problemMessages } from '../../core/http/problem-details';
import { HOMEWORK_FILE_ACCEPT, HOMEWORK_FILE_MAX_COUNT, homeworkFileProblem, HomeworkFileProblem } from '../student-homework/homework-file.rules';
import { firstValueFrom } from 'rxjs';
import { DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { ToastService } from '../../shared/services/toast.service';
import { trackByStudent } from '../../shared/models/track-by-student';
import {
  ArchiveAssignmentCommand,
  AssignmentDto,
  AssignmentsClient,
  AssignmentSubmissionDto,
  AssignmentSubmissionMode,
  CloseAssignmentCommand,
  GradeAssignmentCommand,
  HomeworkCompletion,
  HomeworkFileInfoDto,
  MarkHomeworkCompletionCommand,
} from '../../web-api-client';
import { AcademicsLookups } from '../academics/academics-lookups.service';
import { WorksheetApi } from './worksheet.api';
import {
  buildPublishCommand,
  campusForCourse,
  buildUpdateCommand,
  dueAfterNowValidator,
  dueNotBeforePublishedValidator,
  distinctValues,
  filterAssignments,
  gradeSectionLabel,
  GradeDraft,
  HomeworkStatusFilter,
  toDateTimeLocal,
  gradeDraftError,
  HOMEWORK_FEEDBACK_MAX_LENGTH,
  HOMEWORK_INSTRUCTIONS_MAX_LENGTH,
  HOMEWORK_TITLE_MAX_LENGTH,
} from './homework-assignments.logic';

/**
 * The teacher's homework screen (EDP-61): publish an assignment to a course and see the homework already published to it.
 * The server checks the course belongs to the signed-in teacher (or an administrator) and the campus, and refuses a due date
 * before the publish time; the form shows the same rules first. A teacher grades the class and downloads the files students handed in.
 */
@Component({
  selector: 'app-homework-assignments-page',
  imports: [
    MatTableModule,
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatDatepickerModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    DataTableComponent,
    PageHeaderComponent,
  ],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './homework-assignments.page.html',
  styleUrls: ['../academics/academics.css', './homework-assignments.page.css'],
})
export class HomeworkAssignmentsPage {
  protected readonly trackByStudent = trackByStudent;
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
  /** The list filters: status and the due-date range, applied to the loaded list. */
  protected readonly statusFilter = signal<HomeworkStatusFilter>('all');
  protected readonly dueFrom = signal('');
  protected readonly dueTo = signal('');
  protected readonly toPickerDate = toPickerDate;
  protected readonly fromPickerDate = fromPickerDate;
  protected readonly campusFilter = signal('');
  protected readonly gradeSectionFilter = signal('');
  protected readonly subjectFilter = signal('');
  protected readonly visibleRows = computed(() =>
    filterAssignments(this.list() ?? [], {
      status: this.statusFilter(),
      dueFrom: this.dueFrom(),
      dueTo: this.dueTo(),
      campus: this.campusFilter(),
      gradeSection: this.gradeSectionFilter(),
      subject: this.subjectFilter(),
    })
  );
  /** The choices of each list filter, taken from the homework the teacher can see. */
  protected readonly campusChoices = computed(() => distinctValues(this.list() ?? [], (a) => a.campusName));
  protected readonly gradeSectionChoices = computed(() => distinctValues(this.list() ?? [], gradeSectionLabel));
  protected readonly subjectChoices = computed(() => distinctValues(this.list() ?? [], (a) => a.courseName));
  /** The assignment being edited, or null while no edit is open. */
  protected readonly editing = signal<AssignmentDto | null>(null);
  protected readonly editError = signal<string | null>(null);
  protected readonly editBusy = signal(false);
  protected readonly editForm = inject(FormBuilder).group({
    title: ['', [Validators.required, Validators.maxLength(HOMEWORK_TITLE_MAX_LENGTH)]],
    instructions: ['', Validators.maxLength(HOMEWORK_INSTRUCTIONS_MAX_LENGTH)],
    dueAt: ['', [Validators.required, dueNotBeforePublishedValidator(() => this.editing()?.publishedAt ?? null)]],
  });
  protected readonly listError = signal<string | null>(null);
  protected readonly formError = signal<string | null>(null);
  protected readonly busy = signal(false);
  private readonly document = inject(DOCUMENT);

  /** The assignment being graded, its class roster with the saved grades, and the grades typed but not yet saved. */
  protected readonly graded = signal<AssignmentDto | null>(null);
  /** The worksheets attached to the homework being graded, and the state of the attach control (EDP-64). */
  protected readonly worksheets = signal<readonly HomeworkFileInfoDto[]>([]);
  protected readonly worksheetError = signal<string | null>(null);
  protected readonly attachingWorksheet = signal(false);
  protected readonly worksheetAccept = HOMEWORK_FILE_ACCEPT;
  protected readonly maxWorksheets = HOMEWORK_FILE_MAX_COUNT;
  /** Files chosen in the publish form, attached to the homework once it is published (EDP-61). */
  protected readonly publishFiles = signal<readonly File[]>([]);
  /** The homework that is published but still waits for some of its files; a retry attaches the rest without publishing again. */
  protected readonly pendingAttachmentsOf = signal<string | null>(null);
  protected readonly publishFilesError = signal<string | null>(null);
  private readonly worksheetFiles = inject(WorksheetApi);
  protected readonly roster = signal<readonly AssignmentSubmissionDto[] | null>(null);
  protected readonly rosterError = signal<string | null>(null);
  protected readonly drafts = signal<Readonly<Record<string, GradeDraft>>>({});
  protected readonly gradeErrors = signal<Readonly<Record<string, string>>>({});
  protected readonly feedbackMax = HOMEWORK_FEEDBACK_MAX_LENGTH;

  protected readonly columns: DataTableColumn<AssignmentDto>[] = [
    { key: 'title', header: $localize`:@@homework.colTitle:Title`, valueFn: (a) => a.title },
    { key: 'courseName', header: $localize`:@@homework.colSubject:Subject`, valueFn: (a) => a.courseName },
    { key: 'gradeSection', header: $localize`:@@homework.colGradeSection:Grade / Section`, valueFn: (a) => [a.classLevel, a.sectionNames].filter(Boolean).join(' / ') },
    { key: 'teacherName', header: $localize`:@@homework.colTeacher:Teacher`, valueFn: (a) => a.teacherName },
    { key: 'campusName', header: $localize`:@@homework.colCampus:Campus`, valueFn: (a) => a.campusName },
    { key: 'publishedAt', header: $localize`:@@homework.colPublished:Published`, valueFn: (a) => new Date(a.publishedAt).toLocaleString() },
    { key: 'dueAt', header: $localize`:@@homework.colDue:Due`, valueFn: (a) => new Date(a.dueAt).toLocaleString() },
    { key: 'mode', header: $localize`:@@homework.colMode:Submission`, valueFn: (a) => this.modeLabel(a.submissionMode) },
    { key: 'maxMarks', header: $localize`:@@homework.colMaxMarks:Max marks`, valueFn: (a) => a.maxMarks ?? '' },
    { key: 'submitted', header: $localize`:@@homework.colSubmittedCount:Submitted`, valueFn: (a) => `${a.submittedCount} / ${a.rosterCount}` },
    { key: 'status', header: $localize`:@@homework.colStatus:Status`, valueFn: (a) => (a.isClosed ? $localize`:@@homework.statusClosed:Closed` : $localize`:@@homework.statusOpen:Open`) },
  ];

  constructor() {
    this.lookups.loadCourses();
    this.lookups.loadOfferings();
    this.form.controls.courseId.valueChanges.pipe(takeUntilDestroyed()).subscribe((courseId) => this.loadList(courseId));
    // Opened from a lesson on My Teaching Day (courseId=...): the lesson's course is chosen (EDP-63).
    const linkedCourse = inject(ActivatedRoute).snapshot.queryParamMap.get('courseId');
    if (linkedCourse) {
      this.form.controls.courseId.setValue(linkedCourse);
    }
  }

  /** Opens the edit form with the assignment's current title, instructions and due time. */
  protected openEdit(assignment: AssignmentDto): void {
    this.editError.set(null);
    this.editing.set(assignment);
    this.editForm.reset({
      title: assignment.title,
      instructions: assignment.instructions ?? '',
      dueAt: toDateTimeLocal(assignment.dueAt),
    });
  }

  protected cancelEdit(): void {
    this.editing.set(null);
    this.editError.set(null);
  }

  /** Saves the edited title, instructions and due time, then shows the list again. */
  protected saveEdit(): void {
    const assignment = this.editing();
    if (!assignment || this.editBusy()) return;
    if (this.editForm.invalid) {
      this.editForm.markAllAsTouched();
      return;
    }
    this.editBusy.set(true);
    this.editError.set(null);
    this.assignments.updateAssignment(buildUpdateCommand(assignment.id, this.editForm.getRawValue())).subscribe({
      next: () => {
        this.editBusy.set(false);
        this.editing.set(null);
        this.toast.success($localize`:@@homework.updated:Homework updated.`);
        this.reloadList();
      },
      error: (error: unknown) => {
        this.editBusy.set(false);
        this.editError.set(problemMessages(error)[0]);
      },
    });
  }

  /** The verdicts a teacher can mark a student's homework with (EDP-61). "Not marked" is shown until one is chosen. */
  protected readonly completionChoices = [HomeworkCompletion.Completed, HomeworkCompletion.Incomplete, HomeworkCompletion.Missing];

  /**
   * The verdict of a roster row, or null when none is marked. The generated client types a nullable enum on a response as a class
   * (the OpenAPI schema is oneOf null and the enum), but on the wire it is the enum name, so the value is read as the enum.
   */
  protected verdictOf(row: AssignmentSubmissionDto): HomeworkCompletion | null {
    return (row.completion as unknown as HomeworkCompletion | undefined) ?? null;
  }

  protected completionLabel(value: HomeworkCompletion): string {
    if (value === HomeworkCompletion.Completed) return $localize`:@@homework.completionCompleted:Completed`;
    if (value === HomeworkCompletion.Incomplete) return $localize`:@@homework.completionIncomplete:Incomplete`;
    return $localize`:@@homework.completionMissing:Missing`;
  }

  protected modeLabel(mode: AssignmentSubmissionMode): string {
    return mode === AssignmentSubmissionMode.DigitalUpload
      ? $localize`:@@homework.modeDigital:Digital upload`
      : $localize`:@@homework.modePhysical:Physical notebook`;
  }

  protected openGrading(assignment: AssignmentDto): void {
    this.graded.set(assignment);
    this.roster.set(null);
    this.rosterError.set(null);
    this.drafts.set({});
    this.gradeErrors.set({});
    this.loadWorksheets(assignment.id);
    this.assignments.getAssignmentSubmissions(assignment.id).subscribe({
      next: (rows) => {
        this.roster.set(rows);
        this.drafts.set(Object.fromEntries(rows.map((row) => [row.studentId, { score: row.score ?? null, feedback: row.feedback ?? '' }])));
      },
      error: (error: unknown) => this.rosterError.set(problemMessages(error)[0]),
    });
  }

  /** Downloads one file a student handed in. The server answers as an attachment, so the browser saves it. */
  protected downloadSubmission(assignment: AssignmentDto, row: AssignmentSubmissionDto, submitted: HomeworkFileInfoDto): void {
    this.assignments.getSubmissionFile(assignment.id, row.studentId, submitted.id).subscribe({
      next: (file) => {
        const url = URL.createObjectURL(file.data);
        const link = this.document.createElement('a');
        link.href = url;
        link.download = submitted.fileName;
        link.click();
        URL.revokeObjectURL(url);
      },
      error: (error: unknown) => this.toast.error(error),
    });
  }

  protected submittedLabel(row: AssignmentSubmissionDto): string {
    return row.submittedAt
      ? new Date(row.submittedAt).toLocaleString()
      : $localize`:@@homework.notHandedIn:Not handed in`;
  }

  /** Records the teacher's verdict on a student's homework. The score stays as it is (EDP-61). */
  protected markCompletion(assignment: AssignmentDto, row: AssignmentSubmissionDto, completion: HomeworkCompletion): void {
    this.assignments
      .markHomeworkCompletion(new MarkHomeworkCompletionCommand({ assignmentId: assignment.id, studentId: row.studentId, completion }))
      .subscribe({
        next: () => {
          this.toast.success($localize`:@@homework.completionSaved:Status saved.`);
          this.roster.update((rows) =>
            (rows ?? []).map((item) => (item.studentId === row.studentId ? Object.assign(new AssignmentSubmissionDto(item), { completion }) : item))
          );
        },
        error: (error: unknown) => this.toast.error(error),
      });
  }

  /** Closes an assignment so it takes no more hand-ins, then shows the list again. */
  protected closeHomework(assignment: AssignmentDto): void {
    this.assignments.closeAssignment(new CloseAssignmentCommand({ assignmentId: assignment.id })).subscribe({
      next: () => this.reloadList(),
      error: (error: unknown) => this.toast.error(error),
    });
  }

  /** Archives an assignment: it leaves the list, and its hand-ins are kept. */
  protected archiveHomework(assignment: AssignmentDto): void {
    this.assignments.archiveAssignment(new ArchiveAssignmentCommand({ assignmentId: assignment.id })).subscribe({
      next: () => this.reloadList(),
      error: (error: unknown) => this.toast.error(error),
    });
  }

  private reloadList(): void {
    const courseId = this.form.controls.courseId.value;
    if (courseId) this.loadList(courseId);
  }

  protected draftOf(studentId: string): GradeDraft {
    return this.drafts()[studentId] ?? { score: null, feedback: '' };
  }

  protected setScore(studentId: string, value: string): void {
    const score = value.trim() === '' ? null : Number(value);
    this.updateDraft(studentId, { ...this.draftOf(studentId), score });
  }

  protected setFeedback(studentId: string, value: string): void {
    this.updateDraft(studentId, { ...this.draftOf(studentId), feedback: value });
  }

  /** Why a row cannot be saved yet, or null. Shown next to the row before any request is sent. */
  protected rowError(studentId: string): string | null {
    const assignment = this.graded();
    if (!assignment?.maxMarks) return null;
    const code = gradeDraftError(this.draftOf(studentId), assignment.maxMarks);
    if (code === 'scoreRequired') return $localize`:@@homework.scoreRequired:Enter a score.`;
    if (code === 'scoreRange') return $localize`:@@homework.scoreRange:The score is between zero and the maximum marks.`;
    if (code === 'feedbackTooLong') return $localize`:@@homework.feedbackTooLong:Feedback is too long.`;
    return this.gradeErrors()[studentId] || null;
  }

  protected saveGrade(row: AssignmentSubmissionDto): void {
    const assignment = this.graded();
    const draft = this.draftOf(row.studentId);
    if (!assignment || this.rowError(row.studentId) !== null || draft.score === null) return;
    this.assignments
      .gradeAssignment(new GradeAssignmentCommand({ assignmentId: assignment.id, studentId: row.studentId, score: draft.score, feedback: draft.feedback.trim() || undefined }))
      .subscribe({
        next: () => {
          this.toast.success($localize`:@@homework.graded:Grade saved.`);
          this.updateRoster(row.studentId, draft);
          this.setRowError(row.studentId, null);
        },
        error: (error: unknown) => this.setRowError(row.studentId, problemMessages(error)[0]),
      });
  }

  private updateDraft(studentId: string, draft: GradeDraft): void {
    this.drafts.update((all) => ({ ...all, [studentId]: draft }));
  }

  private updateRoster(studentId: string, saved: GradeDraft): void {
    this.roster.update((rows) =>
      (rows ?? []).map((row) =>
        row.studentId === studentId
          ? new AssignmentSubmissionDto({
              studentId,
              firstName: row.firstName,
              lastName: row.lastName,
              rollNumber: row.rollNumber,
              score: saved.score ?? undefined,
              feedback: saved.feedback.trim() || undefined,
              submittedAt: row.submittedAt,
              files: row.files,
              completion: row.completion,
              isLate: row.isLate,
            })
          : row
      )
    );
  }

  private setRowError(studentId: string, message: string | null): void {
    this.gradeErrors.update((all) => ({ ...all, [studentId]: message ?? '' }));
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

  protected publish(): void {
    const waiting = this.pendingAttachmentsOf();
    if (waiting) {
      void this.attachPendingFiles(waiting);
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
        this.form.patchValue({ title: '', instructions: '', dueAt: '', maxMarks: null });
        this.loadList(value.courseId);
        this.openPublished(value.courseId, id);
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

  /** Opens the homework just published, so the teacher can attach worksheets to it straight away (EDP-61). */
  private openPublished(courseId: string, assignmentId: string): void {
    this.assignments.getAssignments(courseId).subscribe({
      next: (rows) => {
        const published = rows.find((row) => row.id === assignmentId);
        if (published) this.openGrading(published);
      },
    });
  }

  /** Lists the worksheets the homework already has, for the grading panel. */
  private loadWorksheets(assignmentId: string): void {
    this.worksheetError.set(null);
    this.assignments.getWorksheets(assignmentId).subscribe({
      next: (list) => this.worksheets.set(list),
      error: (error: unknown) => this.worksheetError.set(problemMessages(error)[0]),
    });
  }

  /** Checks the chosen worksheet, then attaches it to the homework (EDP-64). A wrong file is refused before any request. */
  protected async chooseWorksheet(assignment: AssignmentDto, event: Event): Promise<void> {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = '';
    if (!file) {
      return;
    }

    this.worksheetError.set(null);
    if (this.worksheets().length >= HOMEWORK_FILE_MAX_COUNT) {
      this.worksheetError.set($localize`:@@homework.worksheetLimit:A homework takes at most three worksheets.`);
      return;
    }
    const problem = await homeworkFileProblem(file);
    if (problem) {
      this.worksheetError.set(worksheetProblemMessage(problem));
      return;
    }

    this.attachingWorksheet.set(true);
    this.worksheetFiles.upload(assignment.id, file).subscribe({
      next: () => {
        this.attachingWorksheet.set(false);
        this.loadWorksheets(assignment.id);
      },
      error: (error: unknown) => {
        this.attachingWorksheet.set(false);
        this.worksheetError.set(problemMessages(error)[0]);
      },
    });
  }

}

/** The message for a worksheet the browser refused before sending it (EDP-64). */
function worksheetProblemMessage(problem: HomeworkFileProblem): string {
  return problem === 'too-large'
    ? $localize`:@@homework.worksheetTooLarge:The file is larger than 10 MB.`
    : $localize`:@@homework.worksheetType:Attach a PDF, PNG, JPEG or WebP file.`;
}
