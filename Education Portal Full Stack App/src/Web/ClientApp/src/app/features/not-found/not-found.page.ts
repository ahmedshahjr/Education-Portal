import { ChangeDetectionStrategy, Component } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { RouterLink } from '@angular/router';
import { AccessNoticeComponent } from '../../shared/components/access-notice/access-notice.component';

/**
 * Shown for an address the app does not have. It replaces the silent redirect to the home page (EDP-99), so a mistyped
 * or old link says so instead of landing somewhere the user did not ask for.
 */
@Component({
  selector: 'app-not-found-page',
  imports: [MatButtonModule, RouterLink, AccessNoticeComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './not-found.page.html',
  styleUrl: './not-found.page.scss',
})
export class NotFoundPage {
  protected readonly title = $localize`:@@notFound.title:Page not found`;
  protected readonly message = $localize`:@@notFound.message:The address you opened does not match a page in the portal. Check the address, or go back to your home page.`;
}
