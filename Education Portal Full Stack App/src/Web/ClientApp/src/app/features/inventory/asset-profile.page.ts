import { ChangeDetectionStrategy, Component, effect, inject, input, signal, untracked } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatTabsModule } from '@angular/material/tabs';
import { RouterLink } from '@angular/router';
import { formatCalendarDate } from '../../core/i18n/calendar-date.pipe';
import { LocaleService } from '../../core/i18n/locale.service';
import { problemMessages } from '../../core/http/problem-details';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { InventoryClient, InventoryUnitDto } from '../../web-api-client';
import { AssetCustodyTimelineComponent } from './asset-custody-timeline.component';
import { formatCost, statusLabel } from './inventory.logic';

/**
 * One serialized asset on its own page (EDP-68, EDP-124): its profile and custody timeline. The server decides whether the
 * user may see it: another school's or campus's asset is refused.
 */
@Component({
  selector: 'app-asset-profile-page',
  imports: [RouterLink, MatButtonModule, MatCardModule, MatTabsModule, PageHeaderComponent, LoadingStateComponent, AssetCustodyTimelineComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './asset-profile.page.html',
  styleUrl: './asset-profile.page.css',
})
export class AssetProfilePage {
  private readonly inventory = inject(InventoryClient);
  private readonly locale = inject(LocaleService);
  protected readonly pageTitle = $localize`:@@inventory.profileTitle:Asset`;
  protected readonly notRecorded = $localize`:@@inventory.profile.notRecorded:Not recorded`;
  protected readonly notHeld = $localize`:@@inventory.profile.notHeld:Not held`;

  /** The asset's public id, from the route. */
  readonly id = input.required<string>();

  protected readonly unit = signal<InventoryUnitDto | null>(null);
  protected readonly loadError = signal<string | null>(null);

  constructor() {
    effect(() => {
      const id = this.id();
      untracked(() => this.load(id));
    });
  }

  protected readonly statusText = statusLabel;

  protected costText(cost: number | null | undefined): string {
    return formatCost(cost, this.locale.culture) ?? this.notRecorded;
  }

  protected dateText(value: Date | null | undefined): string {
    return value ? formatCalendarDate(value, this.locale.culture) : this.notRecorded;
  }

  private load(id: string): void {
    this.unit.set(null);
    this.loadError.set(null);
    this.inventory.getUnit(id).subscribe({
      next: (unit) => this.unit.set(unit),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }
}
