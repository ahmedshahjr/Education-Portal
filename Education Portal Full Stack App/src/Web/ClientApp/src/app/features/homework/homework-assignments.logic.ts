import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';
import { AssignmentSubmissionMode, ClassOfferingDto, CourseDto, PublishAssignmentCommand, UpdateAssignmentCommand } from '../../web-api-client';

/** The longest title and instructions the server accepts (Assignment.TitleMaxLength, InstructionsMaxLength). */
export const HOMEWORK_TITLE_MAX_LENGTH = 200;
export const HOMEWORK_INSTRUCTIONS_MAX_LENGTH = 4000;

/** The campus of a course: the campus of its class offering, or null when the class is not on a campus. */
export function campusForCourse(
  courses: readonly CourseDto[],
  offerings: readonly ClassOfferingDto[],
  courseId: string
): string | null {
  const course = courses.find((c) => c.id === courseId);
  const offering = course ? offerings.find((o) => o.id === course.classOfferingId) : undefined;
  return offering?.campusId ?? null;
}

/** The due date must be later than now, as the server checks it against the publish time. */
export function dueAfterNowValidator(now: () => Date = () => new Date()): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const value = control.value as string | null;
    if (!value) return null;
    const due = new Date(value);
    return Number.isNaN(due.getTime()) || due.getTime() <= now().getTime() ? { dueInPast: true } : null;
  };
}

export interface PublishFormValue {
  courseId: string;
  campusId: string;
  title: string;
  instructions: string;
  dueAt: string;
  submissionMode: AssignmentSubmissionMode;
  maxMarks: number | null;
}

/** Builds the publish command from the form. The publish time is the moment of the request. */
export function buildPublishCommand(value: PublishFormValue, now: Date): PublishAssignmentCommand {
  return new PublishAssignmentCommand({
    courseId: value.courseId,
    campusId: value.campusId,
    title: value.title.trim(),
    instructions: value.instructions.trim() || undefined,
    publishedAt: now,
    dueAt: new Date(value.dueAt),
    submissionMode: value.submissionMode,
    maxMarks: value.maxMarks ?? undefined,
  });
}

/** The longest feedback the server accepts (Assignment.FeedbackMaxLength). */
export const HOMEWORK_FEEDBACK_MAX_LENGTH = 1000;

/** One student's grade as typed on the grading table, before it is saved. */
export interface GradeDraft {
  score: number | null;
  feedback: string;
}

/** The reason a grade cannot be saved, or null when it can. The same rules as the server (GradeAssignmentCommandValidator, Grade). */
export function gradeDraftError(draft: GradeDraft, maxMarks: number): 'scoreRequired' | 'scoreRange' | 'feedbackTooLong' | null {
  if (draft.score === null || Number.isNaN(draft.score)) return 'scoreRequired';
  if (draft.score < 0 || draft.score > maxMarks) return 'scoreRange';
  if (draft.feedback.trim().length > HOMEWORK_FEEDBACK_MAX_LENGTH) return 'feedbackTooLong';
  return null;
}

/**
 * The client mirror of the server rule that an assignment is not due before it was published (AGENTS.md section 2, client mirrors
 * server validation). The publish time is read when the value is checked, so the form stays right after an assignment is chosen.
 */
export function dueNotBeforePublishedValidator(publishedAt: () => Date | null): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const value = control.value as string | null;
    const published = publishedAt();
    if (!value || !published) return null;
    const due = new Date(value);
    return !Number.isNaN(due.getTime()) && due.getTime() < published.getTime() ? { dueBeforePublished: true } : null;
  };
}

/** The status choices of the homework list. */
export type HomeworkStatusFilter = 'all' | 'open' | 'closed';

/** The fields of a homework row that the list filters on. */
export interface HomeworkFilterRow {
  isClosed: boolean;
  dueAt: Date | string;
  campusName: string;
  courseName: string;
  classLevel: string;
  sectionNames: string;
}

export interface HomeworkListFilter {
  status: HomeworkStatusFilter;
  /** A calendar day (yyyy-mm-dd) from which the due date counts, or empty for no lower limit. */
  dueFrom: string;
  /** A calendar day (yyyy-mm-dd) up to which the due date counts, or empty for no upper limit. */
  dueTo: string;
  /** The campus name to show, or empty for every campus. */
  campus: string;
  /** The grade and section label to show (see gradeSectionLabel), or empty for every class. */
  gradeSection: string;
  /** The subject (course name) to show, or empty for every subject. */
  subject: string;
}

/** The grade and section of a row as one label, for example "Class 5 / A, B". */
export function gradeSectionLabel(row: Pick<HomeworkFilterRow, 'classLevel' | 'sectionNames'>): string {
  return row.sectionNames ? `${row.classLevel} / ${row.sectionNames}` : row.classLevel;
}

/** The distinct, sorted values of one filter column, for the choices of a filter. */
export function distinctValues<T>(rows: readonly T[], value: (row: T) => string): string[] {
  return [...new Set(rows.map(value).filter((v) => v !== ''))].sort((a, b) => a.localeCompare(b));
}

/** The homework rows that match the list filter. Dates are read in the user's time zone, one whole day at a time. */
export function filterAssignments<T extends HomeworkFilterRow>(rows: readonly T[], filter: HomeworkListFilter): T[] {
  const from = filter.dueFrom ? new Date(`${filter.dueFrom}T00:00:00`).getTime() : null;
  const to = filter.dueTo ? new Date(`${filter.dueTo}T23:59:59.999`).getTime() : null;
  return rows.filter((row) => {
    if (filter.status === 'open' && row.isClosed) return false;
    if (filter.status === 'closed' && !row.isClosed) return false;
    if (filter.campus && row.campusName !== filter.campus) return false;
    if (filter.gradeSection && gradeSectionLabel(row) !== filter.gradeSection) return false;
    if (filter.subject && row.courseName !== filter.subject) return false;
    const due = new Date(row.dueAt).getTime();
    if (from !== null && due < from) return false;
    if (to !== null && due > to) return false;
    return true;
  });
}

/** An ISO time as the value of a datetime-local field, in the user's time zone. */
export function toDateTimeLocal(iso: Date | string): string {
  const date = new Date(iso);
  const pad = (n: number) => String(n).padStart(2, '0');
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}T${pad(date.getHours())}:${pad(date.getMinutes())}`;
}

export interface EditFormValue {
  title: string;
  instructions: string;
  dueAt: string;
}

/** The edit command for one assignment. Maximum marks are not edited, so hand-ins already graded are not re-scored. */
export function buildUpdateCommand(assignmentId: string, value: EditFormValue): UpdateAssignmentCommand {
  return new UpdateAssignmentCommand({
    assignmentId,
    title: value.title.trim(),
    instructions: value.instructions.trim() || undefined,
    dueAt: new Date(value.dueAt),
  });
}
