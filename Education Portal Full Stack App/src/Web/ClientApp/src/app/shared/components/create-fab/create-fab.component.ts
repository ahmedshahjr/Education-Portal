import { ChangeDetectionStrategy, Component, computed, DestroyRef, DOCUMENT, inject, input, output, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatTooltipModule } from '@angular/material/tooltip';
import { Params, RouterLink } from '@angular/router';
import { LayoutService } from '../../../core/layout/layout.service';
import { RightsService } from '../../../core/rights/rights.service';
import { AccessRight, ModuleCode } from '../../../web-api-client';
import { AppIconName } from '../../models/navigation.models';
import { AppIconComponent } from '../app-icon/app-icon.component';

/**
 * Rights-gated primary creation FAB (UI-1.4).
 * Renders only on screens with one clear CREATE action when the user holds the module's Create right.
 * Hides automatically while scrolling down, when the mobile drawer or customizer is open, or while a dialog is open.
 */
@Component({
  selector: 'app-create-fab',
  imports: [MatButtonModule, MatTooltipModule, RouterLink, AppIconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './create-fab.component.html',
  styleUrl: './create-fab.component.scss',
})
export class CreateFabComponent {
  private readonly rights = inject(RightsService);
  private readonly layout = inject(LayoutService);
  private readonly dialog = inject(MatDialog);
  private readonly document = inject(DOCUMENT);
  private readonly destroyRef = inject(DestroyRef);

  readonly module = input.required<ModuleCode>();
  readonly label = input.required<string>();
  readonly icon = input<AppIconName>('plus');
  readonly route = input<string | readonly string[] | null>(null);
  readonly queryParams = input<Params | null>(null);
  readonly pressed = output<void>();

  private readonly hiddenByScroll = signal(false);
  private lastScrollY = 0;

  protected readonly visible = computed(
    () =>
      this.rights.can(this.module(), AccessRight.Create) &&
      !this.layout.customizerOpen() &&
      !this.layout.mobileDrawerOpen() &&
      !this.hiddenByScroll() &&
      this.dialog.openDialogs.length === 0,
  );

  constructor() {
    const win = this.document.defaultView;
    if (!win) {
      return;
    }
    const onScroll = () => {
      const y = win.scrollY;
      if (y > 120 && y > this.lastScrollY + 8) {
        this.hiddenByScroll.set(true);
      } else if (y < this.lastScrollY - 8 || y <= 60) {
        this.hiddenByScroll.set(false);
      }
      this.lastScrollY = y;
    };
    win.addEventListener('scroll', onScroll, { passive: true });
    this.destroyRef.onDestroy(() => win.removeEventListener('scroll', onScroll));
  }
}
