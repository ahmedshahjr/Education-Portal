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
  ['transport/vehicles/new', 'opened by the Add vehicle button on the transport screen'],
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
