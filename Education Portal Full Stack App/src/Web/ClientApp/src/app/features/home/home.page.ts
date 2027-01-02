import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { RouterLink } from '@angular/router';
import { BrandingService } from '../../core/branding/branding.service';
import { VisibleNavigationService } from '../../core/layout/visible-navigation.service';
import { RightsService } from '../../core/rights/rights.service';
import { AccessRight, ModuleCode } from '../../web-api-client';
import { AppIconComponent } from '../../shared/components/app-icon/app-icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { MasterOverviewComponent } from '../overview/master-overview.component';
import { SchoolOverviewComponent } from '../overview/school-overview/school-overview.component';
import { DashboardKpisComponent } from './dashboard-kpis/dashboard-kpis.component';

/**
 * The start page after sign-in. The master tenant (the software seller, which owns no school) sees every school and its
 * campuses; staff see their greeting, headline KPI cards, role-filtered card sets and charts; parents and students see a
 * greeting and quick shortcuts with no administrative KPI tiles.
 */
@Component({
  selector: 'app-home-page',
  imports: [MatCardModule, RouterLink, AppIconComponent, PageHeaderComponent, MasterOverviewComponent, DashboardKpisComponent, SchoolOverviewComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './home.page.html',
  styleUrl: './home.page.scss',
})
export class HomePage {
  protected readonly branding = inject(BrandingService);
  private readonly rights = inject(RightsService);
  private readonly visibleNav = inject(VisibleNavigationService);

  /** Parents and students see a calm greeting + quick shortcuts instead of administrative KPI cards. */
  protected readonly isParentOrStudent = computed(() => this.rights.isParent() || this.rights.isStudent());

  /** Role-filtered quick shortcuts sourced strictly from the user's visible navigation. */
  protected readonly shortcuts = computed(() =>
    this.visibleNav
      .destinations()
      .filter((item) => item.route !== '/' && item.route !== '/home')
      .slice(0, 8)
  );

  /** Charts are for staff who may view campuses; the server checks again on every request. */
  protected readonly showCharts = computed(
    () => this.rights.can(ModuleCode.Campus, AccessRight.View) && !this.isParentOrStudent()
  );
}
