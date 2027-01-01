import { ChangeDetectionStrategy, Component, computed, input, model, output, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { AppIconComponent } from '../app-icon/app-icon.component';
import { SearchInputComponent } from '../search-input/search-input.component';

/** One active filter pill shown beneath the toolbar. */
export interface FilterChip {
  readonly key: string;
  readonly label: string;
  readonly value: string;
}

/**
 * Reusable MaterialM filter bar (UI-2.2):
 * - Search-left (`app-search-input` or projected `[filter-search]`) + inline `[filter-controls]` + action-right `[filter-actions]`.
 * - Active filter chips row with RTL-safe dismiss buttons and a Clear all action.
 * - Responsive advanced filters (`[filter-advanced]`): 290px inline-end drawer on desktop (`>= md`), bottom sheet (`90dvh`, safe-area) on mobile (`< md`).
 */
@Component({
  selector: 'app-filter-bar',
  imports: [MatButtonModule, AppIconComponent, SearchInputComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './filter-bar.component.html',
  styleUrl: './filter-bar.component.scss',
})
export class FilterBarComponent {
  readonly searchable = input(true);
  readonly searchPlaceholder = input($localize`:@@dataTable.search:Search records...`);
  readonly searchTerm = model('');

  /** Active filter chips rendered under the toolbar. */
  readonly activeChips = input<readonly FilterChip[]>([]);

  /** Shows the Filters trigger button and opens the 290px desktop drawer / mobile bottom sheet. */
  readonly hasAdvanced = input(false);

  /** Optional badge count override; defaults to `activeChips().length`. */
  readonly activeCount = input<number | null>(null);

  readonly chipRemove = output<string>();
  readonly clearAll = output<void>();
  readonly applyAdvanced = output<void>();

  protected readonly drawerOpen = signal(false);

  protected readonly resolvedCount = computed(() => this.activeCount() ?? this.activeChips().length);
  protected readonly hasActiveFilters = computed(() => this.activeChips().length > 0 || this.resolvedCount() > 0);

  protected openDrawer(): void {
    this.drawerOpen.set(true);
  }

  protected closeDrawer(): void {
    this.drawerOpen.set(false);
  }

  protected applyAndClose(): void {
    this.applyAdvanced.emit();
    this.drawerOpen.set(false);
  }

  protected removeChip(key: string): void {
    this.chipRemove.emit(key);
  }

  protected clear(): void {
    this.searchTerm.set('');
    this.clearAll.emit();
  }

  protected removeChipLabel(chip: FilterChip): string {
    return $localize`:@@filterBar.removeFilter:Remove filter ${chip.label}:label:`;
  }
}
