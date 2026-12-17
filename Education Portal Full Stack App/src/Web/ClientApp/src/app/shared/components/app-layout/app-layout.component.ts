import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatSidenavModule } from '@angular/material/sidenav';
import { MatTooltipModule } from '@angular/material/tooltip';
import { RouterOutlet } from '@angular/router';
import { LayoutService } from '../../../core/layout/layout.service';
import { AppIconComponent } from '../app-icon/app-icon.component';
import { TrialBannerComponent } from '../trial-banner/trial-banner.component';
import { LicenseBannerComponent } from '../license-banner/license-banner.component';
import { ThemeCustomizerComponent } from '../customizer-drawer/customizer-drawer.component';
import { SidebarComponent } from '../sidebar/sidebar.component';
import { TopbarComponent } from '../topbar/topbar.component';

@Component({
  selector: 'app-layout',
  imports: [
    RouterOutlet,
    MatSidenavModule,
    MatButtonModule,
    MatTooltipModule,
    SidebarComponent,
    TopbarComponent,
    ThemeCustomizerComponent,
    AppIconComponent,
    TrialBannerComponent,
    LicenseBannerComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './app-layout.component.html',
  styleUrl: './app-layout.component.scss',
})
export class AppLayoutComponent {
  protected readonly layout = inject(LayoutService);
}
