import { DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { RouterLink } from '@angular/router';
import { CampusFilterComponent, CampusOption } from '../../../shared/components/campus-filter/campus-filter.component';
import { loadCampusOptions } from '../../../shared/components/campus-filter/load-campus-options';
import { CampusesClient, DashboardClient, DashboardKpisDto, KpiCardDto } from '../../../web-api-client';
import { kpiCardsToCsv } from './kpi-csv';

/**
 * The live KPI cards of the school dashboard (EDP-50). The server decides which cards the user may see and filters every number
 * by campus; this component only shows them, filters by campus, links each card to its screen and exports what is on screen.
 * A card the server leaves out is not drawn, so a user without a module or right sees fewer cards, not zeros.
 */
@Component({
  selector: 'app-dashboard-kpis',
  imports: [DecimalPipe, MatButtonModule, MatCardModule, RouterLink, CampusFilterComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './dashboard-kpis.component.html',
  styleUrl: './dashboard-kpis.component.scss',
})
export class DashboardKpisComponent {
  private readonly dashboard = inject(DashboardClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly cards = signal<KpiCardDto[] | null>(null);
  protected readonly failed = signal(false);
  protected readonly campuses = signal<readonly CampusOption[]>([]);
  protected readonly selectedCampus = signal<string | null>(null);

  constructor() {
    this.load();
    loadCampusOptions(this.campusesClient, this.campuses, (id) => this.choose(id));
  }

  /** Filters every card to one campus, or to all campuses for `null`. */
  protected choose(campusId: string | null): void {
    this.selectedCampus.set(campusId);
    this.load();
  }

  private load(): void {
    this.failed.set(false);
    this.dashboard
      .getKpis(this.selectedCampus() ?? undefined)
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
      case 'active-staff':
        return $localize`:@@dashboard.kpi.activeStaff:Active staff`;
      default:
        return '';
    }
  }

  /** The screen a card drills into, or null when the card has none. */
  protected drillDown(card: KpiCardDto): string | null {
    switch (card.key) {
      case 'active-students':
        return '/students';
      case 'active-staff':
        return '/staff';
      default:
        return null;
    }
  }

  /** Exports the cards on screen as CSV, so the file shows the same numbers as the page. */
  protected exportCsv(): void {
    const cards = this.cards();
    if (!cards || cards.length === 0) {
      return;
    }
    const allCampuses = $localize`:@@dashboard.kpi.allCampuses:All campuses`;
    const csv = kpiCardsToCsv(cards, (card) => this.label(card), allCampuses);
    const url = URL.createObjectURL(new Blob([csv], { type: 'text/csv;charset=utf-8' }));
    const link = document.createElement('a');
    link.href = url;
    link.download = 'dashboard-kpis.csv';
    link.click();
    URL.revokeObjectURL(url);
  }
}
