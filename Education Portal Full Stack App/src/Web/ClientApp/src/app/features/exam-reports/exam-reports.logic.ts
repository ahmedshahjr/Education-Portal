import { ExamResultRowDto, ExamTermDto } from '../../web-api-client';

/** The pass or fail choice on the report list (EDP-37): every student, only those who passed, or only those who did not. */
export type ResultFilter = 'all' | 'passed' | 'failed';

/**
 * Whether a student passed the term: true when every paper that counts (not exempt) is passed, false when one is not, and null
 * while a paper still has no score. An absent paper counts as not passed.
 */
export function overallPassed(row: ExamResultRowDto): boolean | null {
  if (row.subjects.some((subject) => subject.isPending)) {
    return null;
  }
  return row.subjects.filter((subject) => !subject.isExempt).every((subject) => subject.passed);
}

/** The students to show for a pass or fail choice. A student with a paper still pending is shown only under All. */
export function filterByResult(rows: readonly ExamResultRowDto[], filter: ResultFilter): readonly ExamResultRowDto[] {
  if (filter === 'all') {
    return rows;
  }
  const wanted = filter === 'passed';
  return rows.filter((row) => overallPassed(row) === wanted);
}

/** The academic years of a list of terms, once each, in order. */
export function academicYearsOf(terms: readonly ExamTermDto[]): string[] {
  return [...new Set(terms.map((term) => term.academicYear))].sort((a, b) => a.localeCompare(b));
}

/** The terms of one academic year, or every term when no year is chosen. */
export function termsOfYear(terms: readonly ExamTermDto[], academicYear: string): readonly ExamTermDto[] {
  return academicYear === '' ? terms : terms.filter((term) => term.academicYear === academicYear);
}
