import { describe, expect, it } from 'vitest';
import { AccessRight } from '../../web-api-client';
import { APP_NAV_SECTIONS, visibleNavSections } from './navigation';
import { MODULE_CODES } from '../modules/modules.service';

const routesOf = (sections: ReturnType<typeof visibleNavSections>): string[] =>
  sections.flatMap((s) => s.items.map((i) => i.route ?? i.id));

describe('navigation visibility', () => {
  it('shows admissions and households to a school user with the module and View right', () => {
    const sections = visibleNavSections(
      APP_NAV_SECTIONS,
      false,
      false,
      new Set([MODULE_CODES.admissions, MODULE_CODES.students]),
      () => true,
    );

    expect(routesOf(sections)).toContain('/admissions');
    expect(routesOf(sections)).toContain('/households');
  });

  it('hides admissions when the school has the module off', () => {
    const sections = visibleNavSections(APP_NAV_SECTIONS, false, false, new Set([MODULE_CODES.students]), () => true);

    expect(routesOf(sections)).not.toContain('/admissions');
    expect(routesOf(sections)).toContain('/households');
  });

  it('hides admissions and households when the user lacks the View right', () => {
    const noRights = (_module: unknown, right: AccessRight) => right !== AccessRight.View;
    const sections = visibleNavSections(
      APP_NAV_SECTIONS,
      false,
      false,
      new Set([MODULE_CODES.admissions, MODULE_CODES.students]),
      noRights,
    );

    expect(routesOf(sections)).not.toContain('/admissions');
    expect(routesOf(sections)).not.toContain('/households');
  });

  it('shows events to a school user with the School module and Create right, and hides it without Create', () => {
    const withCreate = visibleNavSections(APP_NAV_SECTIONS, false, false, new Set([MODULE_CODES.school]), () => true);
    const viewOnly = visibleNavSections(APP_NAV_SECTIONS, false, false, new Set([MODULE_CODES.school]), (_m: unknown, right: AccessRight) => right !== AccessRight.Create);

    expect(routesOf(withCreate)).toContain('/events');
    expect(routesOf(viewOnly)).not.toContain('/events');
  });

  it('shows student admissions to a school user with the Students module and Create right only', () => {
    const withCreate = visibleNavSections(APP_NAV_SECTIONS, false, false, new Set([MODULE_CODES.students]), () => true);
    const viewOnly = visibleNavSections(APP_NAV_SECTIONS, false, false, new Set([MODULE_CODES.students]), (_m: unknown, right: AccessRight) => right !== AccessRight.Create);

    expect(routesOf(withCreate)).toContain('/student-admissions');
    expect(routesOf(viewOnly)).not.toContain('/student-admissions');
  });

  it('hides school items from the master tenant', () => {
    const sections = visibleNavSections(
      APP_NAV_SECTIONS,
      true,
      true,
      new Set([MODULE_CODES.admissions, MODULE_CODES.students]),
      () => true,
    );

    expect(routesOf(sections)).not.toContain('/admissions');
    expect(routesOf(sections)).not.toContain('/households');
  });
  it('shows exam terms to a school user with the Exams module and View right, and hides it without the right', () => {
    const withRight = visibleNavSections(APP_NAV_SECTIONS, false, false, new Set([MODULE_CODES.exams]), () => true);
    const withoutRight = visibleNavSections(APP_NAV_SECTIONS, false, false, new Set([MODULE_CODES.exams]), (_m: unknown, right: AccessRight) => right !== AccessRight.View);

    expect(routesOf(withRight)).toContain('/exam-terms');
    expect(routesOf(withoutRight)).not.toContain('/exam-terms');
  });
});
