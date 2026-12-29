import { SectionListItemDto } from '../../web-api-client';
import { classSectionLabel } from '../school-page/school-page.labels';

/**
 * The names of the sections as the attendance screens show them (EDP-33): the class and the section, such as
 * "Class 5 - A", because a section's own name repeats from class to class. The campus and the academic year are added
 * only when the list spans more than one of them.
 */
export function sectionLabels(sections: readonly SectionListItemDto[]): ReadonlyMap<string, string> {
  const manyCampuses = new Set(sections.map((s) => s.campusId)).size > 1;
  const manyYears = new Set(sections.map((s) => s.academicYear)).size > 1;
  return new Map(
    sections.map((s) => {
      const year = manyYears ? ` (${s.academicYear})` : '';
      const campus = manyCampuses ? ` · ${s.campusName}` : '';
      return [s.sectionId, `${classSectionLabel(s.level, s.name)}${year}${campus}`];
    })
  );
}
