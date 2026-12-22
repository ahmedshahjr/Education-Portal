import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';
import { AssignmentSubmissionMode, ClassOfferingDto, CourseDto, PublishAssignmentCommand } from '../../web-api-client';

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
