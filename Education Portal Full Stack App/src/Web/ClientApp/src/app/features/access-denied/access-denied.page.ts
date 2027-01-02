import { Location } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { RouterLink } from '@angular/router';
import { AccessNoticeComponent } from '../../shared/components/access-notice/access-notice.component';

/**
 * Shown when a route refuses the user: no right in the module, the module off for the school, or a page for another role.
 * The server refuses the same requests again; this only says so clearly instead of showing a blank page.
 */
@Component({
  selector: 'app-access-denied-page',
  imports: [MatButtonModule, RouterLink, AccessNoticeComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './access-denied.page.html',
  styleUrl: './access-denied.page.scss',
})
export class AccessDeniedPage {
  private readonly location = inject(Location);

  protected readonly title = $localize`:@@accessDenied.title:You cannot open this page`;
  protected readonly message = $localize`:@@accessDenied.message:This page is not available for your role or your school. Ask your school administrator if you need access.`;

  protected goBack(): void {
    this.location.back();
  }
}
