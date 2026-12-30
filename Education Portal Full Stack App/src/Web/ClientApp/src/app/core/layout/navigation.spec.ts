import { describe, expect, it } from 'vitest';
import { AccessRight } from '../../web-api-client';
import { APP_NAV_SECTIONS, visibleNavSections } from './navigation';
import { MODULE_CODES } from '../modules/modules.service';

/** Every route in the visible menu, including the items inside a collapsible group. */
const routesOf = (sections: ReturnType<typeof visibleNavSections>): string[] => {
  const walk = (items: readonly { route?: string; id: string; children?: readonly unknown[] }[]): string[] =>
    items.flatMap((i) => [i.route ?? i.id, ...walk((i.children ?? []) as typeof items)]);
  return sections.flatMap((s) => walk(s.items));
};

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

  it('shows the school calendar only with the Academic setup View right, as the calendar API asks', () => {
    const modules = new Set([MODULE_CODES.school, MODULE_CODES.academicSetup]);
    const allowed = visibleNavSections(APP_NAV_SECTIONS, false, false, modules, () => true);
    const noRight = visibleNavSections(APP_NAV_SECTIONS, false, false, modules, (module: unknown) => module !== MODULE_CODES.academicSetup);

    expect(routesOf(allowed)).toContain('/calendar');
    expect(routesOf(noRight)).not.toContain('/calendar');
  });

  it('shows the school page to a school user with the School View right, not only an administrator', () => {
    const allowed = visibleNavSections(APP_NAV_SECTIONS, false, false, new Set([MODULE_CODES.school]), () => true);
    const noRight = visibleNavSections(APP_NAV_SECTIONS, false, false, new Set([MODULE_CODES.school]), () => false);

    expect(routesOf(allowed)).toContain('/school-page');
    expect(routesOf(noRight)).not.toContain('/school-page');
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

describe('navigation grouping by business area (EDP-7)', () => {
  const schoolAreas = ['my-space', 'admissions-students', 'academics', 'people', 'finance', 'campus', 'administration'];

  it('groups the school items under one heading per business area, in that order', () => {
    const ids = APP_NAV_SECTIONS.map((s) => s.id);
    const positions = schoolAreas.map((area) => ids.indexOf(area));

    positions.forEach((position) => expect(position).toBeGreaterThanOrEqual(0));
    expect([...positions].sort((a, b) => a - b)).toEqual(positions);
    for (const area of schoolAreas) {
      const section = APP_NAV_SECTIONS.find((s) => s.id === area)!;
      expect(section.title.length).toBeGreaterThan(0);
      expect(section.items.length).toBeGreaterThan(0);
    }
  });

  it('keeps each item in exactly one area', () => {
    const routes = APP_NAV_SECTIONS.filter((s) => schoolAreas.includes(s.id))
      .flatMap((s) => s.items.map((i) => i.id));
    expect(new Set(routes).size).toBe(routes.length);
  });

  it('shows People to an HR Manager with the Staff View right, and hides Roles without Users & Roles', () => {
    const hrRight = (module: unknown, right: AccessRight) => module === MODULE_CODES.staff && right === AccessRight.View;
    const sections = visibleNavSections(APP_NAV_SECTIONS, false, false, new Set([MODULE_CODES.staff]), hrRight);
    const routes = routesOf(sections);

    expect(routes).toContain('/people');
    expect(routes).not.toContain('/roles');
    expect(sections.map((s) => s.id)).toContain('administration');
  });

  it('shows Roles to a user with the Users & Roles View right, and hides People without the Staff right', () => {
    const rolesRight = (module: unknown, right: AccessRight) => module === MODULE_CODES.usersRoles && right === AccessRight.View;
    const sections = visibleNavSections(APP_NAV_SECTIONS, false, false, new Set([MODULE_CODES.usersRoles]), rolesRight);
    const routes = routesOf(sections);

    expect(routes).toContain('/roles');
    expect(routes).not.toContain('/people');
  });

  it('hides People and Roles from the master tenant (they are school menus)', () => {
    const sections = visibleNavSections(APP_NAV_SECTIONS, true, true, new Set([MODULE_CODES.staff, MODULE_CODES.usersRoles]), () => true);
    const routes = routesOf(sections);

    expect(routes).not.toContain('/people');
    expect(routes).not.toContain('/roles');
  });
});

describe('clubs menu item (EDP-99)', () => {
  it('shows Clubs only when both Academic setup and Clubs modules are on', () => {
    const both = visibleNavSections(APP_NAV_SECTIONS, false, false, new Set([MODULE_CODES.academicSetup, MODULE_CODES.clubs]), () => true);
    const onlyAcademic = visibleNavSections(APP_NAV_SECTIONS, false, false, new Set([MODULE_CODES.academicSetup]), () => true);

    expect(routesOf(both)).toContain('/clubs');
    expect(routesOf(onlyAcademic)).not.toContain('/clubs');
  });
});


describe('menu icons are distinct (EDP-97)', () => {
  it('gives every menu item and submenu its own icon, so no two rows look the same', () => {
    const icons: string[] = [];
    const walk = (items: readonly { icon: string; children?: readonly { icon: string; children?: unknown }[] }[]) => {
      for (const item of items) {
        icons.push(item.icon);
        if (item.children) {
          walk(item.children as typeof items);
        }
      }
    };
    walk(APP_NAV_SECTIONS.flatMap((section) => section.items));

    const counts = new Map<string, number>();
    icons.forEach((icon) => counts.set(icon, (counts.get(icon) ?? 0) + 1));
    const duplicates = [...counts].filter(([, count]) => count > 1).map(([icon]) => icon);

    expect(duplicates, 'every menu item needs its own icon').toEqual([]);
  });
  it('shows a student and a parent their own pages and no staff screen, whatever view rights they hold', () => {
    const modules = new Set([MODULE_CODES.students, MODULE_CODES.timetable, MODULE_CODES.exams]);
    const ids = (isParent: boolean, isStudent: boolean) =>
      JSON.stringify(visibleNavSections(APP_NAV_SECTIONS, false, false, modules, () => true, isParent, isStudent));

    const student = ids(false, true);
    expect(student).toContain('"my-timetable"');
    expect(student).not.toContain('"students"');
    expect(student).not.toContain('"my-teaching-day"');

    const parent = ids(true, false);
    expect(parent).toContain('"my-children"');
    expect(parent).not.toContain('"my-results"');
    expect(parent).not.toContain('"mark-sheets"');

    const staff = ids(false, false);
    expect(staff).toContain('"students"');
    // The teacher portal is listed only for a person on the staff (EDP-63).
    expect(staff).not.toContain('"my-teaching-day"');
    expect(JSON.stringify(visibleNavSections(APP_NAV_SECTIONS, false, false, modules, () => true, false, false, true))).toContain('"my-teaching-day"');
    expect(staff).not.toContain('"my-timetable"');
  });
});
