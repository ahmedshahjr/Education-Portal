import { classSectionLabel } from '../school-page/school-page.labels';
import { ExamResultRowDto, ExamTermDto } from '../../web-api-client';

/** The pass or fail choice on the report list (EDP-37): every student, only those who passed, or only those who did not. */
export type ResultFilter = 'all' | 'passed' | 'failed';

/** The students to show for a pass or fail choice. A student with a paper still pending is shown only under All. */
export function filterByResult(rows: readonly ExamResultRowDto[], filter: ResultFilter): readonly ExamResultRowDto[] {
  if (filter === 'all') {
    return rows;
  }
  const wanted = filter === 'passed';
  return rows.filter((row) => row.passed === wanted);
}

/** The academic years of a list of terms, once each, in order. */
export function academicYearsOf(terms: readonly ExamTermDto[]): string[] {
  return [...new Set(terms.map((term) => term.academicYear))].sort((a, b) => a.localeCompare(b));
}

/** The terms of one academic year, or every term when no year is chosen. */
export function termsOfYear(terms: readonly ExamTermDto[], academicYear: string): readonly ExamTermDto[] {
  return academicYear === '' ? terms : terms.filter((term) => term.academicYear === academicYear);
}

/** The published terms of a list: only those have results to print. */
export function publishedTerms(terms: readonly ExamTermDto[]): readonly ExamTermDto[] {
  return terms.filter((term) => term.isPublished);
}

/** The classes and sections of a list of results, once each, in the order they appear. */
export function classSectionsOf(rows: readonly ExamResultRowDto[]): string[] {
  return [...new Set(rows.map((row) => classSectionLabel(row.classLevel, row.sectionName)))];
}

/** The class and section behind a label, for the server's filter on the batch downloads; undefined for all classes. */
export function classSectionOf(rows: readonly ExamResultRowDto[], label: string): ExamResultRowDto | undefined {
  return label === '' ? undefined : rows.find((row) => classSectionLabel(row.classLevel, row.sectionName) === label);
}

/** The students of one class and section, or every student when none is chosen. */
export function filterByClassSection(rows: readonly ExamResultRowDto[], label: string): readonly ExamResultRowDto[] {
  return label === '' ? rows : rows.filter((row) => classSectionLabel(row.classLevel, row.sectionName) === label);
}
