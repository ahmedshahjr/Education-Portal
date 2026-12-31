import { MarkSheetListItemDto } from '../../web-api-client';
import { classLevelLabel } from '../school-page/school-page.labels';

/** A mark sheet covers its whole class, so the label names the class and the sections it has, such as "Class 5 - A, B". */
export function classSectionsLabel(row: MarkSheetListItemDto): string {
  const level = classLevelLabel(row.classLevel);
  return row.sectionNames.length === 0 ? level : `${level} - ${row.sectionNames.join(', ')}`;
}
