import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { LocalDatePipe } from '../../core/i18n/local-date.pipe';
import { problemMessages } from '../../core/http/problem-details';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { AssignmentSubmissionMode, HomeworkFileInfoDto, HomeworkStatus, MyHomeworkDto, StudentPortalClient } from '../../web-api-client';
import { HOMEWORK_FILE_ACCEPT, HOMEWORK_FILE_MAX_COUNT, homeworkFileProblem, HomeworkFileProblem } from './homework-file.rules';
import { downloadFileName, HomeworkFileApi, saveDownload } from './homework-file.api';
import { WorksheetApi } from '../homework/worksheet.api';

/**
 * The homework published to the signed-in student's classes (EDP-64). The server returns only the classes the student is enrolled
 * in, soonest due first. A student hands in a marked homework or uploads a PDF, PNG, JPEG or WebP file for an online one (EDP-61).
 */
@Component({
  selector: 'app-student-homework-page',
  imports: [
    MatTableModule,
    DecimalPipe,
    LocalDatePipe,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatSelectModule,
    PageHeaderComponent,
    LoadingStateComponent,
    EmptyStateComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './student-homework.page.html',
  styleUrl: './student-homework.page.css',
})
export class StudentHomeworkPage {
  private readonly studentPortal = inject(StudentPortalClient);
  private readonly homeworkFiles = inject(HomeworkFileApi);
  private readonly worksheetFiles = inject(WorksheetApi);

  protected readonly assignments = signal<readonly MyHomeworkDto[] | null>(null);
  /** The course the list is filtered to; an empty string shows every subject (EDP-64). */
  protected readonly subject = signal('');
  /** The homework open in the detail view, by id (EDP-64). */
  private readonly selectedId = signal<string | null>(null);
  protected readonly subjects = computed(() =>
    [...new Set((this.assignments() ?? []).map((item) => item.courseName))].sort((a, b) => a.localeCompare(b)),
  );
  protected readonly visibleAssignments = computed(() => {
    const subject = this.subject();
    return (this.assignments() ?? []).filter((item) => subject === '' || item.courseName === subject);
  });
  protected readonly selected = computed(() => (this.assignments() ?? []).find((item) => item.id === this.selectedId()) ?? null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly handInError = signal<string | null>(null);
  protected readonly handingIn = signal<string | null>(null);

  protected readonly fileError = signal<string | null>(null);
  protected readonly uploadingId = signal<string | null>(null);
  protected readonly downloadingId = signal<string | null>(null);
  /** The files the student uploaded for each homework, by assignment id, oldest first. */
  protected readonly files = signal<Readonly<Record<string, readonly HomeworkFileInfoDto[]>>>({});
  protected readonly maxFiles = HOMEWORK_FILE_MAX_COUNT;
  /** The teacher's worksheets for each homework, by assignment id, loaded when its detail view opens (EDP-64). */
  protected readonly worksheetsByAssignment = signal<Readonly<Record<string, readonly HomeworkFileInfoDto[]>>>({});

  protected readonly submissionMode = AssignmentSubmissionMode;
  protected readonly fileAccept = HOMEWORK_FILE_ACCEPT;

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loadError.set(null);
    this.studentPortal.getMyHomework().subscribe({
      next: (items) => {
        this.assignments.set(items);
        items.filter((item) => item.submissionMode === AssignmentSubmissionMode.DigitalUpload).forEach((item) => this.loadFiles(item.id));
      },
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  protected openDetail(item: MyHomeworkDto): void {
    this.selectedId.set(item.id);
    this.loadWorksheets(item.id);
  }

  /** The teacher's worksheets for one homework, shown in its detail view. */
  protected worksheetsOf(assignmentId: string): readonly HomeworkFileInfoDto[] {
    return this.worksheetsByAssignment()[assignmentId] ?? [];
  }

  private loadWorksheets(assignmentId: string): void {
    this.studentPortal.getMyHomeworkWorksheets(assignmentId).subscribe({
      next: (list) => this.worksheetsByAssignment.update((all) => ({ ...all, [assignmentId]: list })),
      error: (error: unknown) => this.fileError.set(problemMessages(error)[0]),
    });
  }

  /** Downloads one of the teacher's worksheets for the homework (EDP-64). */
  protected downloadWorksheet(item: MyHomeworkDto, sheet: HomeworkFileInfoDto): void {
    this.fileError.set(null);
    this.worksheetFiles.download(item.id, sheet.id).subscribe({
      next: (response) => {
        if (response.body) {
          saveDownload(response.body, downloadFileName(response));
        }
      },
      error: (error: unknown) => this.fileError.set(problemMessages(error)[0]),
    });
  }

  protected closeDetail(): void {
    this.selectedId.set(null);
  }

  protected statusLabel(status: HomeworkStatus): string {
    return homeworkStatusLabel(status);
  }

  protected statusClass(status: HomeworkStatus): string {
    return `student-homework__badge student-homework__badge--${status.toLowerCase()}`;
  }

  /** Whether the due date has passed: the server then takes no hand-in and no file (EDP-64). */
  protected isPastDue(item: MyHomeworkDto): boolean {
    return new Date(item.dueAt).getTime() < Date.now();
  }

  /** Whether the teacher has marked the student's work (a server null means not marked yet). */
  protected hasGrade(item: MyHomeworkDto): boolean {
    return typeof item.score === 'number';
  }

  /** The student's files for one homework, shown under the upload control. */
  protected filesOf(assignmentId: string): readonly HomeworkFileInfoDto[] {
    return this.files()[assignmentId] ?? [];
  }

  private loadFiles(assignmentId: string): void {
    this.studentPortal.getMyHomeworkFiles(assignmentId).subscribe({
      next: (list) => this.files.update((all) => ({ ...all, [assignmentId]: list })),
      error: (error: unknown) => this.fileError.set(problemMessages(error)[0]),
    });
  }

  /** Marks the assignment as handed in, then reloads the list so the time shows (EDP-64). */
  protected handIn(item: MyHomeworkDto): void {
    this.handInError.set(null);
    this.handingIn.set(item.id);
    this.studentPortal.submitMyHomework(item.id).subscribe({
      next: () => {
        this.handingIn.set(null);
        this.load();
      },
      error: (error: unknown) => {
        this.handingIn.set(null);
        this.handInError.set(problemMessages(error)[0]);
      },
    });
  }

  /** Checks the chosen file, then uploads it for the assignment (EDP-61). A wrong file is refused before any request. */
  protected async chooseFile(item: MyHomeworkDto, event: Event): Promise<void> {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = '';
    if (!file) {
      return;
    }

    this.fileError.set(null);
    if (this.filesOf(item.id).length >= HOMEWORK_FILE_MAX_COUNT) {
      this.fileError.set($localize`:@@studentHomework.fileLimit:A homework takes at most three files. Remove one before you upload another.`);
      return;
    }
    const problem = await homeworkFileProblem(file);
    if (problem) {
      this.fileError.set(fileProblemMessage(problem));
      return;
    }

    this.uploadingId.set(item.id);
    this.homeworkFiles.upload(item.id, file).subscribe({
      next: () => {
        this.uploadingId.set(null);
        this.loadFiles(item.id);
      },
      error: (error: unknown) => {
        this.uploadingId.set(null);
        this.fileError.set(problemMessages(error)[0]);
      },
    });
  }

  /** Downloads one of the student's own files for the assignment (EDP-61). */
  protected downloadFile(item: MyHomeworkDto, file: HomeworkFileInfoDto): void {
    this.fileError.set(null);
    this.downloadingId.set(item.id);
    this.homeworkFiles.download(item.id, file.id).subscribe({
      next: (response) => {
        this.downloadingId.set(null);
        if (response.body) {
          saveDownload(response.body, downloadFileName(response));
        }
      },
      error: (error: unknown) => {
        this.downloadingId.set(null);
        this.fileError.set(problemMessages(error)[0]);
      },
    });
  }
}

/** The label of a homework status badge, shown to the student (EDP-64). */
function homeworkStatusLabel(status: HomeworkStatus): string {
  switch (status) {
    case HomeworkStatus.Pending:
      return $localize`:@@studentHomework.statusPending:Pending`;
    case HomeworkStatus.Submitted:
      return $localize`:@@studentHomework.statusSubmitted:Submitted`;
    case HomeworkStatus.Graded:
      return $localize`:@@studentHomework.statusGraded:Graded`;
    case HomeworkStatus.Overdue:
      return $localize`:@@studentHomework.statusOverdue:Overdue`;
  }
}

/** The message for a file the browser refused before sending it (EDP-61). */
function fileProblemMessage(problem: HomeworkFileProblem): string {
  return problem === 'too-large'
    ? $localize`:@@studentHomework.fileTooLarge:The file is larger than 10 MB.`
    : $localize`:@@studentHomework.fileNotAllowed:Upload a PDF, PNG, JPEG or WebP file.`;
}
