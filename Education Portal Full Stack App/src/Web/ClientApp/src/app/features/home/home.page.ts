import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { AuthService } from '../../core/auth/auth.service';
import { BrandingService } from '../../core/branding/branding.service';
import { RightsService } from '../../core/rights/rights.service';
import { AccessRight, ModuleCode } from '../../web-api-client';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { MasterOverviewComponent } from '../overview/master-overview.component';
import { SchoolOverviewComponent } from '../overview/school-overview/school-overview.component';
import { DashboardKpisComponent } from './dashboard-kpis/dashboard-kpis.component';

/**
 * The start page after sign-in. The master tenant (the software seller, which owns no school) sees every school and its
 * campuses; a school sees its welcome, its KPI cards and, for staff who may view campuses, its charts.
 */
@Component({
  selector: 'app-home-page',
  imports: [MatCardModule, PageHeaderComponent, MasterOverviewComponent, DashboardKpisComponent, SchoolOverviewComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './home.page.html',
  styleUrl: './home.page.scss',
})
export class HomePage {
  protected readonly auth = inject(AuthService);
  protected readonly branding = inject(BrandingService);
  private readonly rights = inject(RightsService);

  /** Charts are for staff who may view campuses; the server checks again on every request. */
  protected readonly showCharts = computed(
    () => this.rights.can(ModuleCode.Campus, AccessRight.View) && !this.rights.isParent() && !this.rights.isStudent()
  );
}
