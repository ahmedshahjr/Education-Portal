import { MarkSheetListItemDto, MarkSheetStatus } from '../../web-api-client';
import { classLevelLabel } from '../school-page/school-page.labels';

/** What the list is narrowed to. An empty value means every one. */
export interface MarkSheetFilter {
  readonly campusId: string;
  readonly academicYear: string;
  readonly examTermId: string;
  readonly classSection: string;
  readonly status: MarkSheetStatus | '';
}

export const NO_FILTER: MarkSheetFilter = { campusId: '', academicYear: '', examTermId: '', classSection: '', status: '' };

export interface FilterOption {
  readonly id: string;
  readonly name: string;
}

/** A mark sheet covers its whole class, so the label names the class and the sections it has, such as "Class 5 - A, B". */
export function classSectionsLabel(row: MarkSheetListItemDto): string {
  const level = classLevelLabel(row.classLevel);
  return row.sectionNames.length === 0 ? level : `${level} - ${row.sectionNames.join(', ')}`;
}

export function filterMarkSheets(rows: readonly MarkSheetListItemDto[], filter: MarkSheetFilter): readonly MarkSheetListItemDto[] {
  return rows.filter(
    (row) =>
      (filter.campusId === '' || row.campusId === filter.campusId) &&
      (filter.academicYear === '' || row.academicYear === filter.academicYear) &&
      (filter.examTermId === '' || row.examTermId === filter.examTermId) &&
      (filter.classSection === '' || classSectionsLabel(row) === filter.classSection) &&
      (filter.status === '' || row.status === filter.status)
  );
}

/** The distinct choices for one filter, in the order the rows give them. */
export function optionsOf(rows: readonly MarkSheetListItemDto[], option: (row: MarkSheetListItemDto) => FilterOption): readonly FilterOption[] {
  return [...new Map(rows.map((row) => option(row)).map((o) => [o.id, o])).values()];
}
