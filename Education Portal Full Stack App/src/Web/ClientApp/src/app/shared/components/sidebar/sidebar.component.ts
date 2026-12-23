import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { MatTooltipModule } from '@angular/material/tooltip';
import { RouterLink, RouterLinkActive } from '@angular/router';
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

  private readonly expandedGroups = signal<Record<string, boolean>>({});

  /**
   * Whether a mouse or pen is over the sidebar. The mini rail expands on this, not on CSS :hover, so a touch tap (which
   * leaves a sticky :hover on touch screens) does not keep the rail open. The overlay in AppLayout uses the same rule.
   */
  protected readonly pointerInside = signal(false);

  protected onPointer(event: PointerEvent, inside: boolean): void {
    if (event.pointerType === 'touch') {
      return;
    }
    this.pointerInside.set(inside);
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
