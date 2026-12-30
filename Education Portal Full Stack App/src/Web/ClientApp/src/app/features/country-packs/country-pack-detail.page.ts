import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { problemMessages } from '../../core/http/problem-details';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { countryTermLabel } from '../../shared/regional/country-terms';
import { identityDocumentLabel } from '../../shared/validation/identity-number-validators';
import { CountryPackDetailDto, CountryPacksClient } from '../../web-api-client';
import { ClearanceRequirementsComponent } from './clearance-requirements.component';

/**
 * Master portal: one country pack version (EDP-26, section 4), with the clearances it requires of staff (EDP-53). The identity documents and regional terms come
 * from the server. The tax, gateway and privacy sections have no data yet and show as not configured.
 */
@Component({
  selector: 'app-country-pack-detail-page',
  imports: [MatCardModule, RouterLink, PageHeaderComponent, EmptyStateComponent, ClearanceRequirementsComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './country-pack-detail.page.html',
  styleUrl: './country-pack-detail.page.css',
})
export class CountryPackDetailPage {
  /** The heading while the pack loads. */
  protected readonly fallbackTitle = $localize`:@@countryPackDetail.title:Country pack`;

  private readonly client = inject(CountryPacksClient);
  private readonly route = inject(ActivatedRoute);

  protected readonly pack = signal<CountryPackDetailDto | null>(null);
  protected readonly loadError = signal<string | null>(null);

  protected readonly documentLabel = identityDocumentLabel;
  protected readonly termLabel = countryTermLabel;

  constructor() {
    this.load();
  }

  protected load(): void {
    const code = this.route.snapshot.paramMap.get('code') ?? '';
    const version = Number(this.route.snapshot.paramMap.get('version'));
    this.loadError.set(null);
    this.client.getCountryPack(code, version).subscribe({
      next: (pack) => this.pack.set(pack),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }
}
