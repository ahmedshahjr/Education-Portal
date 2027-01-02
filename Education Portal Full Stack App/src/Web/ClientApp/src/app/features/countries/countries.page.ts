import { ChangeDetectionStrategy, Component, computed, inject, signal, TemplateRef, viewChild } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { MatTooltipModule } from '@angular/material/tooltip';
import { Router } from '@angular/router';
import { problemMessages } from '../../core/http/problem-details';
import { AppIconComponent } from '../../shared/components/app-icon/app-icon.component';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { FORM_DIALOG, SIDE_DRAWER_DIALOG } from '../../shared/components/entity-form/form-dialog.component';
import { CountryFormPage } from './country-form.page';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { CountriesClient, CountryDto, LanguageDto } from '../../web-api-client';
import { formatPreview } from './country-format';
import { CountryRegionalSettingsDialog } from './country-regional-settings.dialog';

/** The countries are listed in one page: the table pages and searches them. */
const ALL_COUNTRIES = 100;

/** A row of the table, with the names of its languages and a format preview worked out once. */
interface CountryRow {
  readonly country: CountryDto;
  readonly languageNames: string;
  readonly defaultLanguageName: string;
  readonly preview: string;
}

/**
 * Master portal: the countries schools can be assigned to, and for each the languages its schools offer, the default
 * language, the time zone and the currency. Adding and changing one have their own page
 * (`CountryFormPage`); its regional settings are a dialog. Master tenant administrators only; the server
 * enforces it.
 */
@Component({
  selector: 'app-countries-page',
  imports: [MatCardModule, MatButtonModule, MatTooltipModule, AppIconComponent, PageHeaderComponent, EmptyStateComponent, DataTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './countries.page.html',
})
export class CountriesPage {
  private readonly client = inject(CountriesClient);
  private readonly dialog = inject(MatDialog);
  private readonly router = inject(Router);

  protected readonly countries = signal<readonly CountryDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly languages = signal<readonly LanguageDto[]>([]);
  private readonly now = new Date();

  private readonly actionsCell = viewChild.required<TemplateRef<DataTableCellContext<CountryRow>>>('actionsCell');

  protected readonly rows = computed<readonly CountryRow[]>(() => {
    const names = new Map(this.languages().map((language) => [language.code, language.englishName]));
    return (this.countries() ?? []).map((country) => ({
      country,
      languageNames: country.languages.map((code) => names.get(code) ?? code).join(', '),
      defaultLanguageName: names.get(country.defaultLanguage) ?? country.defaultLanguage,
      preview: formatPreview(country, this.now),
    }));
  });

  protected readonly columns = computed<DataTableColumn<CountryRow>[]>(() => [
    { key: 'name', header: $localize`:@@countries.country:Country`, valueFn: (r) => r.country.name },
    { key: 'languages', filter: true, header: $localize`:@@countries.languages:Languages`, valueFn: (r) => r.languageNames },
    { key: 'default', filter: true, header: $localize`:@@countries.defaultLanguage:Default language`, valueFn: (r) => r.defaultLanguageName },
    { key: 'region', header: $localize`:@@countries.region:Time zone and currency`, valueFn: (r) => `${r.country.timeZoneId} · ${r.country.currencyCode}` },
    { key: 'preview', header: $localize`:@@countries.preview:Example`, valueFn: (r) => r.preview, sortable: false },
    { key: 'actions', header: $localize`:@@common.actions:Actions`, sortable: false, align: 'right', cell: this.actionsCell() },
  ]);

  constructor() {
    this.load();
    this.client.getLanguages().subscribe({
      next: (languages) => this.languages.set(languages),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  protected load(): void {
    this.loadError.set(null);
    this.countries.set(null);
    this.client.getCountries(1, ALL_COUNTRIES).subscribe({
      next: (page) => this.countries.set(page.items),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  protected add(): void {
    this.dialog
      .open<CountryFormPage, { countryId?: string }, boolean>(CountryFormPage, { ...SIDE_DRAWER_DIALOG, data: {} })
      .afterClosed()
      .subscribe((saved) => {
        if (saved) {
          this.load();
        }
      });
  }

  protected edit(country: CountryDto): void {
    this.dialog
      .open<CountryFormPage, { countryId?: string }, boolean>(CountryFormPage, { ...SIDE_DRAWER_DIALOG, data: { countryId: country.id } })
      .afterClosed()
      .subscribe((saved) => {
        if (saved) {
          this.load();
        }
      });
  }

  protected editRegional(country: CountryDto): void {
    this.dialog
      .open<CountryRegionalSettingsDialog, CountryDto, boolean>(CountryRegionalSettingsDialog, { ...FORM_DIALOG, data: country })
      .afterClosed()
      .subscribe((saved) => {
        if (saved) {
          this.load();
        }
      });
  }

  protected editLabel(country: CountryDto): string {
    return $localize`:@@countries.editCountry:Edit ${country.name}:COUNTRY:`;
  }

  protected regionalLabel(country: CountryDto): string {
    return $localize`:@@countries.regionalOf:Regional settings of ${country.name}:COUNTRY:`;
  }
}
