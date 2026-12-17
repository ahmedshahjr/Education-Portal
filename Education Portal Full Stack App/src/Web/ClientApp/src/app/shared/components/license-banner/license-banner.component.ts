import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { LicensingClient } from '../../../web-api-client';

/**
 * The banner across a school's pages while its offline licence lease does not allow writes (EDP-21, Read-Only Restricted
 * Mode). It shows nothing for cloud schools, and for the master tenant (which has no school to read).
 */
@Component({
  selector: 'app-license-banner',
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './license-banner.component.html',
  styleUrl: './license-banner.component.scss',
})
export class LicenseBannerComponent implements OnInit {
  private readonly licensing = inject(LicensingClient);

  protected readonly restricted = signal(false);

  ngOnInit(): void {
    this.licensing.getStatus(undefined).subscribe({
      next: (status) => this.restricted.set(status.isRestricted),
      error: () => this.restricted.set(false),
    });
  }
}
