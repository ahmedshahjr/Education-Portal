import { ChangeDetectionStrategy, Component, computed, effect, ElementRef, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatSelectModule } from '@angular/material/select';
import { ActivatedRoute, Router } from '@angular/router';
import { forkJoin, Observable, of } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormPageComponent } from '../../shared/components/entity-form/form-page.component';
import { FormSectionComponent } from '../../shared/components/entity-form/form-section.component';
import { HasUnsavedChanges } from '../../shared/components/entity-form/unsaved-changes.guard';
import { BreadcrumbItem } from '../../shared/models/navigation.models';
import { ToastService } from '../../shared/services/toast.service';
import { CountriesClient, CountryDto, CreateCountryCommand, LanguageDto, UpdateCountryCommand } from '../../web-api-client';
import { supportedValues } from './country-format';
import { defaultLanguageValidator } from '../../shared/validation/country-validators';

/** Every country is loaded at once: there is no request for one country. */
const ALL_COUNTRIES = 100;

/**
 * Adds or changes a country: the languages its schools offer (from those the portal has translations for), the
 * default one, the time zone and the currency. The checks mirror the server's (SEC-INPUT-01), which has the final say.
 */
@Component({
  selector: 'app-country-form-page',
  imports: [ReactiveFormsModule, MatFormFieldModule, MatInputModule, MatSelectModule, FormPageComponent, FormSectionComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './country-form.page.html',
})
export class CountryFormPage implements HasUnsavedChanges {
  private readonly client = inject(CountriesClient);
  private readonly router = inject(Router);
  private readonly dialogRef = inject<MatDialogRef<CountryFormPage, boolean>>(MatDialogRef, { optional: true });
  private readonly dialogData = inject<{ countryId?: string } | null>(MAT_DIALOG_DATA, { optional: true });
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  /** The country to edit, or null to add one. */
  protected readonly id = this.dialogData?.countryId ?? inject(ActivatedRoute, { optional: true })?.snapshot.paramMap.get('countryId') ?? null;
  protected readonly heading = this.id ? $localize`:@@countries.editHeading:Edit country` : $localize`:@@countries.addTitle:Add a country`;
  protected readonly breadcrumbs: readonly BreadcrumbItem[] = [{ label: $localize`:@@countries.title:Countries and languages`, route: '/countries' }, { label: this.heading }];

  private readonly country = signal<CountryDto | null>(null);
  protected readonly subtitle = computed(() => this.country()?.name ?? $localize`:@@form.requiredHint:Fields marked * are required.`);
  protected readonly languages = signal<readonly LanguageDto[]>([]);
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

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
    forkJoin({ languages: this.client.getLanguages(), page: this.id ? this.client.getCountries(1, ALL_COUNTRIES) : of(null) }).subscribe({
      next: ({ languages, page }) => {
        this.languages.set(languages);
        if (page) {
          this.fill(page.items.find((country) => country.id === this.id));
        }
      },
      error: (error: unknown) => this.errors.set(problemMessages(error)),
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

  hasUnsavedChanges(): boolean {
    return this.form.dirty;
  }

  protected back(saved = false): void {
    if (this.dialogRef) {
      this.dialogRef.close(saved);
      return;
    }
    void this.router.navigate(['/countries']);
  }

  protected save(): void {
    if (this.busy() || (this.id !== null && this.country() === null) || !readyToSave(this.form, this.host)) {
      return;
    }

    const value = this.form.getRawValue();
    const changes = { ...value, code: value.code.toUpperCase() };
    const request: Observable<unknown> = this.id
      ? this.client.updateCountry(this.id, new UpdateCountryCommand({ ...changes, id: this.id }))
      : this.client.createCountry(new CreateCountryCommand(changes));

    this.busy.set(true);
    this.errors.set([]);
    request.subscribe({
      next: () => {
        this.form.markAsPristine();
        this.toast.success($localize`:@@countries.saved:${changes.name}:COUNTRY: saved`);
        this.back(true);
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
        this.host.scrollIntoView?.({ block: 'start' });
      },
    });
  }

  /** Fills the form from the country being changed; the code of an existing country is fixed. */
  private fill(country: CountryDto | undefined): void {
    if (!country) {
      this.errors.set([$localize`:@@countries.notFound:This country was not found.`]);
      return;
    }
    this.country.set(country);
    this.form.reset({
      code: country.code,
      name: country.name,
      languages: [...country.languages],
      defaultLanguage: country.defaultLanguage,
      timeZoneId: country.timeZoneId,
      currencyCode: country.currencyCode,
    });
    this.form.controls.code.disable();
  }
}
