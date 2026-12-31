import { AcademicYearDto, AcademicYearStatus, TermDto } from '../../web-api-client';
import { fromApiDate } from './academic-calendar.logic';

/** A year as the table and forms use it: its dates already moved to local calendar days. */
export interface YearRow {
  readonly id: string;
  readonly name: string;
  readonly startDate: Date;
  readonly endDate: Date;
  readonly isCurrent: boolean;
  readonly status: AcademicYearStatus;
  readonly terms: readonly TermRow[];
}

/** A term of a year, with its dates as local calendar days. */
export interface TermRow {
  readonly id: string;
  readonly name: string;
  readonly sequence: number;
  readonly startDate: Date;
  readonly endDate: Date;
}

export function toYearRow(year: AcademicYearDto): YearRow {
  return {
    id: year.id,
    name: year.name,
    startDate: fromApiDate(year.startDate),
    endDate: fromApiDate(year.endDate),
    isCurrent: year.isCurrent,
    status: year.status,
    terms: [...year.terms]
      .sort((a, b) => a.sequence - b.sequence)
      .map((term: TermDto) => ({
        id: term.id,
        name: term.name,
        sequence: term.sequence,
        startDate: fromApiDate(term.startDate),
        endDate: fromApiDate(term.endDate),
      })),
  };
}
