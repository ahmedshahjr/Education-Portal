import { DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatCardModule } from '@angular/material/card';
import { DashboardClient, DashboardKpisDto, KpiCardDto } from '../../../web-api-client';

/**
 * The live KPI cards of the school dashboard (EDP-50). The server decides which cards the user may see; this component only
 * shows them. A card the server leaves out is not drawn, so a user without a module or right sees fewer cards, not zeros.
 */
@Component({
  selector: 'app-dashboard-kpis',
  imports: [DecimalPipe, MatCardModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './dashboard-kpis.component.html',
  styleUrl: './dashboard-kpis.component.scss',
})
export class DashboardKpisComponent {
  private readonly dashboard = inject(DashboardClient);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly cards = signal<KpiCardDto[] | null>(null);
  protected readonly failed = signal(false);

  constructor() {
    this.dashboard
      .getKpis(undefined)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (dto: DashboardKpisDto) => this.cards.set(dto.cards),
        error: () => this.failed.set(true),
      });
  }

  /** The label of a KPI card, by its key. Unknown keys are not shown. */
  protected label(card: KpiCardDto): string {
    switch (card.key) {
      case 'active-students':
        return $localize`:@@dashboard.kpi.activeStudents:Active students`;
      default:
        return '';
    }
  }
}
