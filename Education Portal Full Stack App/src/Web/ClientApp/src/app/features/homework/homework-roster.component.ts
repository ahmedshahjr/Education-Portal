import { DOCUMENT } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, input, OnInit, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { problemMessages } from '../../core/http/problem-details';
import { trackByStudent } from '../../shared/models/track-by-student';
import { ToastService } from '../../shared/services/toast.service';
import {
  AssignmentDto,
  AssignmentsClient,
  AssignmentSubmissionDto,
  GradeAssignmentCommand,
  HomeworkCompletion,
  HomeworkFileInfoDto,
  MarkHomeworkCompletionCommand,
} from '../../web-api-client';
import { gradeDraftError, GradeDraft, HOMEWORK_FEEDBACK_MAX_LENGTH } from './homework-assignments.logic';

/** The class of one homework: who handed in, the grades and the verdicts (EDP-61). */
@Component({
  selector: 'app-homework-roster',
  imports: [MatTableModule, MatButtonModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './homework-roster.component.html',
  styleUrls: ['../academics/academics.css', './homework-assignments.page.css'],
})
export class HomeworkRosterComponent implements OnInit {
  private readonly assignments = inject(AssignmentsClient);
  private readonly toast = inject(ToastService);
  private readonly document = inject(DOCUMENT);

  readonly assignment = input.required<AssignmentDto>();

  protected readonly trackByStudent = trackByStudent;
  protected readonly roster = signal<readonly AssignmentSubmissionDto[] | null>(null);
  protected readonly rosterError = signal<string | null>(null);
  protected readonly drafts = signal<Readonly<Record<string, GradeDraft>>>({});
  protected readonly gradeErrors = signal<Readonly<Record<string, string>>>({});
  protected readonly feedbackMax = HOMEWORK_FEEDBACK_MAX_LENGTH;

  ngOnInit(): void {
    this.assignments.getAssignmentSubmissions(this.assignment().id).subscribe({
      next: (rows) => {
        this.roster.set(rows);
        this.drafts.set(Object.fromEntries(rows.map((row) => [row.studentId, { score: row.score ?? null, feedback: row.feedback ?? '' }])));
      },
      error: (error: unknown) => this.rosterError.set(problemMessages(error)[0]),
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

  /** Downloads one file a student handed in. The server answers as an attachment, so the browser saves it. */
  protected downloadSubmission(row: AssignmentSubmissionDto, submitted: HomeworkFileInfoDto): void {
    this.assignments.getSubmissionFile(this.assignment().id, row.studentId, submitted.id).subscribe({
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
  protected markCompletion(row: AssignmentSubmissionDto, completion: HomeworkCompletion): void {
    this.assignments
      .markHomeworkCompletion(new MarkHomeworkCompletionCommand({ assignmentId: this.assignment().id, studentId: row.studentId, completion }))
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
    const assignment = this.assignment();
    if (!assignment.maxMarks) return null;
    const code = gradeDraftError(this.draftOf(studentId), assignment.maxMarks);
    if (code === 'scoreRequired') return $localize`:@@homework.scoreRequired:Enter a score.`;
    if (code === 'scoreRange') return $localize`:@@homework.scoreRange:The score is between zero and the maximum marks.`;
    if (code === 'feedbackTooLong') return $localize`:@@homework.feedbackTooLong:Feedback is too long.`;
    return this.gradeErrors()[studentId] || null;
  }

  protected saveGrade(row: AssignmentSubmissionDto): void {
    const assignment = this.assignment();
    const draft = this.draftOf(row.studentId);
    if (this.rowError(row.studentId) !== null || draft.score === null) return;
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
}
