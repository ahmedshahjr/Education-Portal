import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { MatMenuModule } from '@angular/material/menu';
import { MatToolbarModule } from '@angular/material/toolbar';
import { MatTooltipModule } from '@angular/material/tooltip';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';
import { BrandingService } from '../../../core/branding/branding.service';
import { CampusScopeService } from '../../../core/campus/campus-scope.service';
import { LayoutService } from '../../../core/layout/layout.service';
import { VisibleNavigationService } from '../../../core/layout/visible-navigation.service';
import { AppIconComponent } from '../app-icon/app-icon.component';
import { LanguageMenuComponent } from '../language-menu/language-menu.component';
import { NotificationBellComponent } from '../notification-bell/notification-bell.component';
import { QuickSearchDialogComponent } from '../quick-search-dialog/quick-search-dialog.component';

/** How many screens the shortcuts grid offers: a 2-column grid of three rows. */
const SHORTCUT_LIMIT = 6;

/**
 * The theme's top bar, reduced to what the portal uses today: sidebar toggle, language, light/dark mode and the account
 * menu.
 */
@Component({
  selector: 'app-topbar',
  imports: [MatToolbarModule, MatButtonModule, MatMenuModule, MatTooltipModule, MatFormFieldModule, MatSelectModule, RouterLink, AppIconComponent, LanguageMenuComponent, NotificationBellComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './topbar.component.html',
  styleUrl: './topbar.component.scss',
})
export class TopbarComponent {
  protected readonly layout = inject(LayoutService);
  protected readonly auth = inject(AuthService);
  protected readonly branding = inject(BrandingService);
  protected readonly campusScope = inject(CampusScopeService);
  private readonly router = inject(Router);
  private readonly dialog = inject(MatDialog);
  private readonly navigation = inject(VisibleNavigationService);

  /** The first screens the user may open, for the shortcuts grid. */
  protected readonly shortcuts = computed(() => this.navigation.destinations().slice(0, SHORTCUT_LIMIT));
  /** The shortcuts button is shown only when there is more than one screen to jump to. */
  protected readonly hasShortcuts = computed(() => this.shortcuts().length > 1);

  constructor() {
    this.campusScope.load();
  }

  protected readonly initials = computed(() => (this.auth.currentUser()?.email ?? '?').slice(0, 2).toUpperCase());
  protected readonly roles = computed(() => this.auth.currentUser()?.roles?.join(', ') || $localize`:@@topbar.member:Member`);

  protected readonly text = {
    switchToLight: $localize`:@@topbar.switchToLight:Switch to light mode`,
    switchToDark: $localize`:@@topbar.switchToDark:Switch to dark mode`,
    lightMode: $localize`:@@topbar.lightMode:Light mode`,
    darkMode: $localize`:@@topbar.darkMode:Dark mode`,
    shortcuts: $localize`:@@topbar.shortcuts:Quick shortcuts`,
    search: $localize`:@@topbar.search:Search screens`,
  };

  protected openSearch(): void {
    this.dialog.open(QuickSearchDialogComponent, { width: 'min(560px, 92vw)', maxWidth: '92vw' });
  }

  protected signOut(): void {
    this.auth.signOut().subscribe({
      next: () => void this.router.navigate(['/login']),
    });
  }
}
