import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { CountryPackDto, CountryPacksClient } from '../../web-api-client';

/** A row of the table, with the status worked out once. */
interface CountryPackRow {
  readonly pack: CountryPackDto;
  readonly status: string;
}

/**
 * Master portal: the country packs the platform ships, one per country and version, with the packs a school is bound
 * to through its country. Read only; master tenant administrators only, the server enforces it.
 */
@Component({
  selector: 'app-country-packs-page',
  imports: [
    ReactiveFormsModule,
    MatCardModule,
    MatFormFieldModule,
    MatSelectModule,
    PageHeaderComponent,
    EmptyStateComponent,
    DataTableComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './country-packs.page.html',
  styleUrl: './country-packs.page.css',
})
export class CountryPacksPage {
  private readonly client = inject(CountryPacksClient);

  protected readonly packs = signal<readonly CountryPackDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);

  /** The status filter: all packs, only the Active ones (bindable), or only the Deprecated ones. */
  protected readonly statusFilter = new FormControl<'all' | 'active' | 'deprecated'>('all', { nonNullable: true });

  protected readonly rows = computed<readonly CountryPackRow[]>(() => {
    const filter = this.statusFilter.value;
    return (this.packs() ?? [])
      .filter((pack) => filter === 'all' || (filter === 'active') === pack.isActive)
      .map((pack) => ({
        pack,
        status: pack.isActive ? $localize`:@@countryPacks.active:Active` : $localize`:@@countryPacks.deprecated:Deprecated`,
      }));
  });

  protected readonly columns: DataTableColumn<CountryPackRow>[] = [
    { key: 'code', header: $localize`:@@countryPacks.code:Code`, valueFn: (r) => r.pack.code },
    { key: 'name', header: $localize`:@@countryPacks.name:Name`, valueFn: (r) => r.pack.name },
    { key: 'version', header: $localize`:@@countryPacks.version:Version`, valueFn: (r) => String(r.pack.version) },
    { key: 'status', header: $localize`:@@countryPacks.status:Status`, valueFn: (r) => r.status },
    { key: 'bound', header: $localize`:@@countryPacks.bound:Bound schools`, valueFn: (r) => String(r.pack.boundSchools) },
  ];

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loadError.set(null);
    this.packs.set(null);
    this.client.getCountryPacks().subscribe({
      next: (packs) => this.packs.set(packs),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }
}
