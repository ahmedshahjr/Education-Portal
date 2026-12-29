import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatTooltipModule } from '@angular/material/tooltip';
import { NavigationEnd, Router, RouterLink, RouterLinkActive } from '@angular/router';
import { filter } from 'rxjs';
import { BrandingService } from '../../../core/branding/branding.service';
import { LayoutService } from '../../../core/layout/layout.service';
import { VisibleNavigationService } from '../../../core/layout/visible-navigation.service';
import { NavItem } from '../../models/navigation.models';
import { AppIconComponent } from '../app-icon/app-icon.component';

@Component({
  selector: 'app-sidebar',
  imports: [RouterLink, RouterLinkActive, MatTooltipModule, AppIconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './sidebar.component.html',
  styleUrl: './sidebar.component.scss',
})
export class SidebarComponent {
  protected readonly layout = inject(LayoutService);
  protected readonly branding = inject(BrandingService);
  protected readonly sections = inject(VisibleNavigationService).sections;

  private readonly router = inject(Router);

  private readonly expandedGroups = signal<Record<string, boolean>>({});

  constructor() {
    this.expandActiveGroups();
    this.router.events
      .pipe(
        filter((event): event is NavigationEnd => event instanceof NavigationEnd),
        takeUntilDestroyed()
      )
      .subscribe(() => this.expandActiveGroups());
  }

  /**
   * Whether a mouse or pen is over the sidebar. The mini rail expands on this, not on CSS :hover, so a touch tap (which
   * leaves a sticky :hover on touch screens) does not keep the rail open. The overlay in AppLayout uses the same rule.
   */
  protected readonly pointerInside = signal(false);
  private readonly keyboardInside = signal(false);

  /** A tooltip names an item only while its label stays hidden; an expanded rail already shows the label. */
  protected readonly showTooltips = computed(
    () => this.layout.isMiniSidebar() && !this.pointerInside() && !this.keyboardInside()
  );

  protected onFocus(target: EventTarget | null): void {
    this.keyboardInside.set(target instanceof Element && target.matches(':focus-visible'));
  }

  protected onPointer(event: PointerEvent, inside: boolean): void {
    if (event.pointerType === 'touch') {
      return;
    }
    this.pointerInside.set(inside);
  }

  /**
   * Opens each submenu that holds the page the user is on, on load, refresh and every navigation (EDP-98). Other submenus
   * keep the state the user gave them, so opening one group does not close another.
   */
  private expandActiveGroups(): void {
    const matchOptions = { paths: 'subset', queryParams: 'ignored', fragment: 'ignored', matrixParams: 'ignored' } as const;
    const active: Record<string, boolean> = {};
    for (const section of this.sections()) {
      for (const item of section.items) {
        if (item.children?.some((child) => child.route !== undefined && this.router.isActive(child.route, matchOptions))) {
          active[item.id] = true;
        }
      }
    }
    if (Object.keys(active).length > 0) {
      this.expandedGroups.update((curr) => ({ ...curr, ...active }));
    }
  }

  protected isExpanded(itemId: string): boolean {
    return !!this.expandedGroups()[itemId];
  }

  protected toggleGroup(item: NavItem): void {
    if (this.layout.isMiniSidebar()) {
      this.layout.setSidebarMode('full');
      this.expandedGroups.update((curr) => ({ ...curr, [item.id]: true }));
      return;
    }
    this.expandedGroups.update((curr) => ({ ...curr, [item.id]: !curr[item.id] }));
  }

  protected onNavigate(): void {
    if (this.layout.isMobile()) {
      this.layout.closeMobileDrawer();
    }
  }
}
