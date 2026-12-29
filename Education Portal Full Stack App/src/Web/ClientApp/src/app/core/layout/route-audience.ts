import { isInAudience, type Audience } from './audience';
import { APP_NAV_SECTIONS, type AppNavItem } from './navigation';

const flatten = (items: readonly AppNavItem[]): readonly AppNavItem[] =>
  items.flatMap((item) => [item, ...flatten(item.children ?? [])]);

const screens = flatten(APP_NAV_SECTIONS.flatMap((section) => section.items)).filter((item) => item.route !== undefined);

/**
 * Whether the screen at a route path (without the leading slash) is for this audience. The side menu is the one list of
 * who each screen is for, so a screen opened from another one (`people/:id`, `campuses/new`) follows the nearest menu
 * item above it. A path under no menu item (the access-denied page) is open to everyone signed in.
 */
export function isRouteForAudience(path: string, audience: Audience): boolean {
  const segments = path.split('/');
  for (let length = segments.length; length > 0; length--) {
    const route = `/${segments.slice(0, length).join('/')}`;
    const items = screens.filter((item) => item.route === route);
    if (items.length > 0) {
      return items.some((item) => isInAudience(item.access, audience));
    }
  }
  return true;
}
