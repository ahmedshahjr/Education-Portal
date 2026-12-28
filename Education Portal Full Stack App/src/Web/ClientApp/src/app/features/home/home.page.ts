import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { AuthService } from '../../core/auth/auth.service';
import { BrandingService } from '../../core/branding/branding.service';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { MasterOverviewComponent } from '../overview/master-overview.component';
import { DashboardKpisComponent } from './dashboard-kpis/dashboard-kpis.component';

/**
 * The start page after sign-in. The master tenant (the software seller, which owns no school) sees every school and its
 * campuses; a school sees its own welcome until its academic dashboards come with the academic modules (MVP step 3).
 */
@Component({
  selector: 'app-home-page',
  imports: [MatCardModule, PageHeaderComponent, MasterOverviewComponent, DashboardKpisComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './home.page.html',
  styleUrl: './home.page.scss',
})
export class HomePage {
  protected readonly auth = inject(AuthService);
  protected readonly branding = inject(BrandingService);
}
