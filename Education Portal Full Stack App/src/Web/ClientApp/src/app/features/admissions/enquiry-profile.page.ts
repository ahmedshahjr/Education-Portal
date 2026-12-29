import { ChangeDetectionStrategy, Component, effect, inject, input, signal, untracked } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { RouterLink } from '@angular/router';
import { problemMessages } from '../../core/http/problem-details';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { AdmissionEnquiryDto, AdmissionsClient } from '../../web-api-client';
import { EnquiryDetailComponent } from './enquiry-detail/enquiry-detail.component';

/**
 * One admission enquiry on its own page (EDP-28, EDP-124). The server decides whether the user may see it: another school's
 * or campus's enquiry is refused.
 */
@Component({
  selector: 'app-enquiry-profile-page',
  imports: [RouterLink, MatButtonModule, MatCardModule, PageHeaderComponent, LoadingStateComponent, EnquiryDetailComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './enquiry-profile.page.html',
})
export class EnquiryProfilePage {
  private readonly client = inject(AdmissionsClient);
  protected readonly pageTitle = $localize`:@@admissions.profileTitle:Admission enquiry`;

  /** The enquiry's public id, from the route. */
  readonly id = input.required<string>();

  protected readonly enquiry = signal<AdmissionEnquiryDto | null>(null);
  protected readonly loadError = signal<string | null>(null);

  constructor() {
    effect(() => {
      const id = this.id();
      untracked(() => {
        this.enquiry.set(null);
        this.load(id);
      });
    });
  }

  /** Reads the enquiry again, after a change on this page. */
  protected reload(): void {
    this.load(this.id());
  }

  private load(id: string): void {
    this.loadError.set(null);
    this.client.getEnquiry(id).subscribe({
      next: (enquiry) => this.enquiry.set(enquiry),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }
}
