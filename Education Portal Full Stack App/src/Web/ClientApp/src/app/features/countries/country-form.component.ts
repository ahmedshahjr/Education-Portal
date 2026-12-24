import { ChangeDetectionStrategy, Component, computed, effect, inject, input, output } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { CountryDto, LanguageDto } from '../../web-api-client';
import { supportedValues } from './country-format';
import { defaultLanguageValidator } from '../../shared/validation/country-validators';

/** What the form asks to save. The code is only sent when a country is added. */
export interface CountryChanges {
  readonly code: string;
  readonly name: string;
  readonly languages: string[];
  readonly defaultLanguage: string;
  readonly timeZoneId: string;
  readonly currencyCode: string;
}

/**
 * Adds or changes a country: the languages its schools offer (from those the portal has translations for), the
 * default one, the time zone and the currency. The checks mirror the server's (SEC-INPUT-01), which has the final say.
 */
@Component({
  selector: 'app-country-form',
  imports: [ReactiveFormsModule, MatCardModule, MatButtonModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './country-form.component.html',
  styleUrl: './country-form.component.css',
})
export class CountryFormComponent {
  /** The country to change, or null to add one. */
  readonly country = input<CountryDto | null>(null);
  readonly languages = input.required<readonly LanguageDto[]>();
  readonly saving = input(false);
  readonly errors = input<readonly string[]>([]);

  readonly save = output<CountryChanges>();
  readonly cancel = output<void>();

  protected readonly timeZones = supportedValues('timeZone');
  protected readonly currencies = supportedValues('currency');

  protected readonly form = inject(FormBuilder).nonNullable.group({
    code: ['', [Validators.required, Validators.pattern(/^[A-Za-z]{2}$/)]],
    name: ['', [Validators.required, Validators.maxLength(100)]],
    languages: [[] as string[], [Validators.required]],
    defaultLanguage: ['', [Validators.required, defaultLanguageValidator]],
    timeZoneId: ['', [Validators.required]],
    currencyCode: ['', [Validators.required, Validators.pattern(/^[A-Z]{3}$/)]],
  });

  private readonly selectedCodes = toSignal(this.form.controls.languages.valueChanges, { initialValue: [] as string[] });

  /** The default language is picked from the languages chosen above. */
  protected readonly chosenLanguages = computed(() =>
    this.languages().filter((language) => this.selectedCodes().includes(language.code))
  );

  constructor() {
    // Fill the form from the country being changed; the code of an existing country is fixed.
    effect(() => {
      const country = this.country();
      this.form.reset({
        code: country?.code ?? '',
        name: country?.name ?? '',
        languages: [...(country?.languages ?? [])],
        defaultLanguage: country?.defaultLanguage ?? '',
        timeZoneId: country?.timeZoneId ?? '',
        currencyCode: country?.currencyCode ?? '',
      });
      if (country) {
        this.form.controls.code.disable();
      } else {
        this.form.controls.code.enable();
      }
    });

    // A default that is no longer among the languages is cleared, so the form can't send it.
    effect(() => {
      const codes = this.selectedCodes();
      const current = this.form.controls.defaultLanguage.value;
      if (current && !codes.includes(current)) {
        this.form.controls.defaultLanguage.setValue(codes.length === 1 ? codes[0] : '');
      }
    });
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    this.save.emit({ ...value, code: value.code.toUpperCase() });
  }
}
