import { computed, inject, Injectable } from '@angular/core';
import { AppIconName, NavItem } from '../../shared/models/navigation.models';
import { AuthService } from '../auth/auth.service';
import { BrandingService } from '../branding/branding.service';
import { ModulesService } from '../modules/modules.service';
import { RightsService } from '../rights/rights.service';
import { ModuleCode } from '../../web-api-client';
import { APP_NAV_SECTIONS, AppNavItem, AppNavSection, visibleNavSections } from './navigation';

/** A screen the signed-in user may open, flattened out of the side menu. */
export interface NavDestination {
  readonly id: string;
  readonly label: string;
  readonly route: string;
  readonly icon: AppIconName;
  /** Where the screen sits in the menu, for example "School" or "Customization · Branding". */
  readonly context: string;
}

/**
 * The side menu as this user sees it. The sidebar, the top bar shortcuts and the quick-jump search all read it here, so
 * they can never disagree about what the user may open. The server still checks every request.
 */
@Injectable({ providedIn: 'root' })
export class VisibleNavigationService {
  private readonly auth = inject(AuthService);
  private readonly branding = inject(BrandingService);
  private readonly modules = inject(ModulesService);
  private readonly rights = inject(RightsService);

  readonly sections = computed<readonly AppNavSection[]>(() =>
    visibleNavSections(
      APP_NAV_SECTIONS,
      this.auth.isAdministrator(),
      this.branding.isMaster(),
      this.modules.enabled(),
      (module, right) => (module === undefined ? this.rights.canAnywhere(right) : this.rights.can(module as ModuleCode, right)),
      this.rights.isParent(),
      this.rights.isStudent(),
      this.rights.isStaff()
    )
  );

  /** Every screen in the visible menu that has a route, in menu order, with its place in the menu. */
  readonly destinations = computed<readonly NavDestination[]>(() =>
    this.sections().flatMap((section) => destinationsOf(section.items, section.title))
  );
}

function destinationsOf(items: readonly AppNavItem[], context: string): NavDestination[] {
  return items.flatMap((item) => {
    const own: NavDestination[] = item.route ? [toDestination(item, context)] : [];
    const children = item.children ? destinationsOf(item.children, contextWithin(context, item.label)) : [];
    return [...own, ...children];
  });
}

/** A group named like the area it sits in adds nothing, so it is not written twice. */
function contextWithin(context: string, group: string): string {
  return context === group ? context : `${context} · ${group}`;
}

function toDestination(item: NavItem, context: string): NavDestination {
  return { id: item.id, label: item.label, route: item.route!, icon: item.icon, context };
}
