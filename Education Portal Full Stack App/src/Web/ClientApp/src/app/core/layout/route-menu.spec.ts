import { describe, expect, it } from 'vitest';
import { routes } from '../../app.routes';
import { APP_NAV_SECTIONS } from './navigation';

/**
 * Every signed-in screen must be reachable from the side menu (AGENTS.md section 6). A screen that is opened from a
 * button on another screen, not from the menu, is listed here with the reason. Routes with a parameter (`:id`) are
 * opened from a list and are not checked.
 */
const REACHED_FROM_ANOTHER_SCREEN: ReadonlyMap<string, string> = new Map([
  ['campuses/new', 'opened by the Add campus button on the campuses list'],
  ['roles/new', 'opened by the Add role button on the roles list'],
  ['schools/new', 'opened by the Add school button on the schools list'],
  ['countries/new', 'opened by the Add country button on the countries list'],
  ['people/new', 'opened by the Add user button on the users list'],
  ['admissions/new', 'opened by the Record enquiry button on the admission enquiries list'],
  ['journal-vouchers/new', 'opened by the Post a voucher button on the journal vouchers screen'],
  ['fees/schedules/new', 'opened by the Set a fee schedule button on the fee schedules screen'],
  ['fees/concessions/new', 'opened by the Propose a concession button on the concessions screen'],
  ['transport/vehicles/new', 'opened by the Add vehicle button on the transport screen'],
  ['academic-calendar/holidays/new', 'opened by the Add holiday button on the academic calendar'],
  ['academic-calendar/events/new', 'opened by the Add event button on the academic calendar'],
  ['class-offerings/new', 'opened by the Add class offering button on the class offerings list'],
  ['exams/grading-scales/new', 'opened by the Add grading scale button on the exams screen'],
  ['school-page/edit', 'opened by the Edit page button on the school page'],
  ['communication/new', 'opened by the New message button on the communication screen'],
  ['clubs/new', 'opened by the Add club button on the clubs list'],
  ['library/books/new', 'opened by the Add a title button on the library screen'],
  ['inventory/new', 'opened by the Register an asset button on the inventory screen'],
  ['homework/new', 'opened by the Publish homework button on the homework list'],
  ['timetable/lessons/new', 'opened by the Add lesson button on the timetable'],
  ['settings/api-tokens/new', 'opened by the New token button on the API tokens screen'],
  ['country-packs/:code/:version', 'opened by a row of the country packs list'],
  ['access-denied', 'shown by a guard when it refuses a screen, not from the menu'],
]);

interface MenuNode {
  readonly route?: string;
  readonly children?: readonly MenuNode[];
}

// A menu item can sit inside a group (for example Customization > Branding), so walk the groups too.
const routesInMenu = (nodes: readonly MenuNode[]): string[] =>
  nodes.flatMap((node) => [...(node.route ? [node.route] : []), ...routesInMenu(node.children ?? [])]);

const menuRoutes = new Set(routesInMenu(APP_NAV_SECTIONS.flatMap((section) => section.items)));

const signedInLayout = routes.find((route) => route.path === '' && route.children !== undefined);
const screenPaths = (signedInLayout?.children ?? [])
  .map((route) => route.path ?? '')
  .filter((path) => path !== '' && path !== '**' && !path.includes(':'));

describe('side menu covers every signed-in screen', () => {
  it('finds the signed-in layout', () => {
    expect(signedInLayout).toBeDefined();
    expect(screenPaths.length).toBeGreaterThan(0);
  });

  for (const path of screenPaths) {
    it(`/${path} has a side-menu item or a stated reason`, () => {
      if (REACHED_FROM_ANOTHER_SCREEN.has(path)) {
        return;
      }

      expect(menuRoutes.has(`/${path}`), `add a menu item for /${path} in navigation.ts`).toBe(true);
    });
  }
});
