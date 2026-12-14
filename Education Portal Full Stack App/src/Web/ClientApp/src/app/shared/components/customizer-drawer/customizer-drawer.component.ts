import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { LocaleService } from '../../../core/i18n/locale.service';
import { LayoutService } from '../../../core/layout/layout.service';
import { AppIconComponent } from '../app-icon/app-icon.component';

/**
 * The theme's settings drawer. These are each user's own display preferences; the accent colour, sidebar colour,
 * logo and favicon belong to the school and are set on the branding page. The theme's LTR/RTL switch is replaced by
 * the language: Arabic and Urdu are laid out right to left.
 */
@Component({
  selector: 'app-theme-customizer',
  imports: [MatButtonModule, AppIconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './customizer-drawer.component.html',
  styleUrl: './customizer-drawer.component.scss',
})
export class ThemeCustomizerComponent {
  protected readonly layout = inject(LayoutService);
  protected readonly locale = inject(LocaleService);

  /** The language replaces the theme's LTR/RTL switch: the direction follows the language. */
  protected chooseLanguage(code: string): void {
    if (code !== this.locale.language) {
      this.locale.changeLanguage(code).subscribe();
    }
  }
}
