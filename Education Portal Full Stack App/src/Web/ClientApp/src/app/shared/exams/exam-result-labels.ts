import { ExamResultSubjectDto } from '../../web-api-client';

/** What a student's papers of one term add up to, as the server works it out (ExamOutcome). Shared by staff, student and parent screens. */
export interface ExamOutcomeView {
  readonly subjects: readonly ExamResultSubjectDto[];
  readonly percentage?: number;
  readonly passed?: boolean;
  readonly grade?: string;
  readonly gradePoints?: number;
}

const pending = () => $localize`:@@examReports.pending:Pending`;
const exempt = () => $localize`:@@examReports.exempt:Exempt`;
const absent = () => $localize`:@@examReports.absent:Absent`;
const passedOrNot = (passed: boolean) => (passed ? $localize`:@@examReports.passed:Passed` : $localize`:@@examReports.notPassed:Not passed`);

/** The marks of one paper: "45/50", or the word for a paper without marks (pending or exempt) and for an absent student. */
export function subjectMarks(subject: ExamResultSubjectDto): string {
  if (subject.isExempt) {
    return exempt();
  }
  if (subject.isPending) {
    return pending();
  }
  return subject.isAbsent ? absent() : `${subject.obtained}/${subject.maximum}`;
}

/** The result of one paper in words. */
export function subjectResult(subject: ExamResultSubjectDto): string {
  return subject.isExempt || subject.isPending || subject.isAbsent ? subjectMarks(subject) : passedOrNot(subject.passed);
}

/** The result of the whole term in words. The server gives none while a paper is pending, and when every paper is exempt. */
export function overallResult(outcome: ExamOutcomeView): string {
  if (outcome.passed == null) {
    return outcome.subjects.some((subject) => subject.isPending) ? pending() : exempt();
  }
  return passedOrNot(outcome.passed);
}

/** The term's percentage, or the word for a result that has none yet. */
export function percentageText(outcome: ExamOutcomeView): string {
  return outcome.percentage == null ? overallResult(outcome) : `${outcome.percentage}%`;
}

/** The letter grade with the grade points when the scale has them, for example "A (4)". Empty when there is no grade. */
export function gradeText(outcome: ExamOutcomeView): string {
  if (outcome.grade == null) {
    return '';
  }
  return outcome.gradePoints == null ? outcome.grade : `${outcome.grade} (${outcome.gradePoints})`;
}
