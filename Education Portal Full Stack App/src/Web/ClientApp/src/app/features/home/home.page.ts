import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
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
import { DashboardFeesChartData, DashboardKpisComponent } from './dashboard-kpis/dashboard-kpis.component';
import { RecentAdmissionsCardComponent } from './recent-admissions/recent-admissions-card.component';

const EMPTY_FEES_CHARTS: DashboardFeesChartData = {
  donutSlices: [],
  donutTotal: '',
  donutSummary: '',
  collectionItems: [],
};

/**
 * The start page after sign-in (UI-3.2):
 * - Master tenant: MasterOverviewComponent (4 KPI + 2 ApexCharts donuts + bar + schools table).
 * - Parent / Student: calm greeting + quick shortcuts (zero administrative KPIs or charts).
 * - School staff: greeting -> 4 headline KPI tiles -> ApexCharts + Recent Admissions -> Filters/Export + grouped role KPI tabs.
 */
@Component({
  selector: 'app-home-page',
  imports: [
    MatCardModule,
    RouterLink,
    AppIconComponent,
    PageHeaderComponent,
    MasterOverviewComponent,
    DashboardKpisComponent,
    SchoolOverviewComponent,
    RecentAdmissionsCardComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './home.page.html',
  styleUrl: './home.page.scss',
})
export class HomePage {
  protected readonly branding = inject(BrandingService);
  private readonly rights = inject(RightsService);
  private readonly visibleNav = inject(VisibleNavigationService);

  protected readonly feesCharts = signal<DashboardFeesChartData>(EMPTY_FEES_CHARTS);

  protected readonly isParentOrStudent = computed(() => this.rights.isParent() || this.rights.isStudent());

  protected readonly shortcuts = computed(() =>
    this.visibleNav
      .destinations()
      .filter((item) => item.route !== '/' && item.route !== '/home')
      .slice(0, 8)
  );

  protected readonly showCharts = computed(
    () => this.rights.can(ModuleCode.Campus, AccessRight.View) && !this.isParentOrStudent()
  );

  protected onFeesCharts(data: DashboardFeesChartData): void {
    this.feesCharts.set(data);
  }
}
