import { ClassLevel } from '../../web-api-client';
import { classLevelLabel } from '../school-page/school-page.labels';

/**
 * The grade's name in the user's language, or nothing when there is none. The generated client types an optional grade
 * as an object, but the value it holds is the enum's name.
 */
export function enquiryLevelLabel(level: unknown): string {
  return level ? classLevelLabel(level as ClassLevel) : '';
}
