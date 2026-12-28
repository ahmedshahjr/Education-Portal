import { ExamTermDto, MarkSheetStatus } from '../../web-api-client';

/** Limits the server also applies (ExamTerm, ExamPaper). The client checks the same numbers before a request is sent. */
export const EXAM_TERM_NAME_MAX_LENGTH = 100;
export const ACADEMIC_YEAR_MAX_LENGTH = 20;
export const RETURN_REMARKS_MAX_LENGTH = 500;
export const PAPER_WEIGHT_MAX = 100;

/** A paper's marks as typed: the maximum must be above zero, the passing marks from 0 up to the maximum. */
export function paperMarksProblem(maximumMarks: number, passingMarks: number): 'maximum' | 'passing' | null {
  if (!(maximumMarks > 0)) {
    return 'maximum';
  }
  if (passingMarks < 0 || passingMarks > maximumMarks) {
    return 'passing';
  }
  return null;
}

/** True when a teacher can send the mark sheet for review: it is open for editing and still a draft or sent back. */
export function canSubmit(status: MarkSheetStatus, editable: boolean): boolean {
  return editable && (status === MarkSheetStatus.Draft || status === MarkSheetStatus.ReturnedForCorrection);
}

/** True when the principal can approve or return a mark sheet, which is only awaiting review once submitted. */
export function canReview(status: MarkSheetStatus): boolean {
  return status === MarkSheetStatus.Submitted;
}

/** True when the principal can open an approved sheet for correction again: not while the results of its term are published. */
export function canReopen(status: MarkSheetStatus, termPublished: boolean): boolean {
  return status === MarkSheetStatus.Approved && !termPublished;
}

/** What the exam term list is narrowed to. An empty value means every one. */
export interface TermFilter {
  readonly campusId: string;
  readonly academicYear: string;
  readonly status: '' | 'published' | 'unpublished';
}

export function filterTerms(terms: readonly ExamTermDto[], filter: TermFilter): readonly ExamTermDto[] {
  return terms.filter(
    (term) =>
      (filter.campusId === '' || term.campusId === filter.campusId) &&
      (filter.academicYear === '' || term.academicYear === filter.academicYear) &&
      (filter.status === '' || term.isPublished === (filter.status === 'published'))
  );
}

/**
 * A mark typed into the roster, or null when it is not a number from 0 to the paper's maximum. The server refuses the same
 * values (EDP-36, the score range), so the grid shows them before any request is sent.
 */
export function parseMarkDraft(draft: string, maximum: number): number | null {
  const text = draft.trim();
  if (text === '') {
    return null;
  }
  const value = Number(text);
  return Number.isFinite(value) && value >= 0 && value <= maximum ? value : null;
}

/** How a student's paper is marked on the roster: a mark, absent (counts as zero) or exempt (left out of the totals) (EDP-10). */
export type PaperFlag = 'none' | 'absent' | 'exempt';

/** The flag a roster row was saved with. */
export function savedFlagOf(row: { isAbsent: boolean; isExempt: boolean }): PaperFlag {
  if (row.isExempt) {
    return 'exempt';
  }
  return row.isAbsent ? 'absent' : 'none';
}
