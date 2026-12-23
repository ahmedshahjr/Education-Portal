import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatMenuModule } from '@angular/material/menu';
import { MatTooltipModule } from '@angular/material/tooltip';
import { LocaleService } from '../../../core/i18n/locale.service';
import { problemMessages } from '../../../core/http/problem-details';
import { AppIconComponent } from '../app-icon/app-icon.component';

/**
 * The language dropdown: the languages the school's country offers, each in its own script. Hidden when the school has
 * only one. Choosing one saves it for this domain and reloads the page in that language and direction.
 */
@Component({
  selector: 'app-language-menu',
  imports: [MatButtonModule, MatMenuModule, MatTooltipModule, AppIconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './language-menu.component.html',
  styleUrl: './language-menu.component.scss',
})
export class LanguageMenuComponent {
  protected readonly locale = inject(LocaleService);

  protected readonly current = computed(
    () => this.locale.languages.find((l) => l.code === this.locale.language)?.nativeName ?? this.locale.language
  );

  protected readonly error = signal<string | null>(null);

  protected choose(code: string): void {
    if (code === this.locale.language) {
      return;
    }

    this.error.set(null);
    this.locale.changeLanguage(code).subscribe({
      error: (error: unknown) => this.error.set(problemMessages(error)[0]),
    });
  }
}
