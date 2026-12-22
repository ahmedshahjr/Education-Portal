import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { MatDialogRef } from '@angular/material/dialog';
import { Router } from '@angular/router';
import { NavDestination, VisibleNavigationService } from '../../../core/layout/visible-navigation.service';
import { AppIconComponent } from '../app-icon/app-icon.component';

/** How many screens are offered before the user types anything. */
const EMPTY_QUERY_LIMIT = 8;

/**
 * Quick-jump search: a dialog that lists the screens the user may open, filtered as they type. It searches the visible
 * side menu only, so it never offers a screen the menu hides, and it makes no request to the server.
 */
@Component({
  selector: 'app-quick-search-dialog',
  imports: [AppIconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './quick-search-dialog.component.html',
  styleUrl: './quick-search-dialog.component.scss',
})
export class QuickSearchDialogComponent {
  protected readonly dialogRef = inject(MatDialogRef<QuickSearchDialogComponent>);
  private readonly router = inject(Router);
  private readonly destinations = inject(VisibleNavigationService).destinations;

  protected readonly placeholder = $localize`:@@quickSearch.placeholder:Search screens`;
  protected readonly closeLabel = $localize`:@@quickSearch.close:Close search`;

  protected readonly query = signal('');
  protected readonly activeIndex = signal(0);

  protected readonly results = computed<readonly NavDestination[]>(() => {
    const all = this.destinations();
    const term = this.query().trim().toLowerCase();
    if (term === '') {
      return all.slice(0, EMPTY_QUERY_LIMIT);
    }
    return all.filter((item) => item.label.toLowerCase().includes(term) || item.context.toLowerCase().includes(term));
  });

  protected onQueryChange(value: string): void {
    this.query.set(value);
    this.activeIndex.set(0);
  }

  protected onKeydown(event: KeyboardEvent): void {
    const last = this.results().length - 1;
    switch (event.key) {
      case 'ArrowDown':
        event.preventDefault();
        this.activeIndex.update((index) => Math.min(index + 1, last));
        break;
      case 'ArrowUp':
        event.preventDefault();
        this.activeIndex.update((index) => Math.max(index - 1, 0));
        break;
      case 'Enter': {
        const target = this.results()[this.activeIndex()];
        if (target) {
          event.preventDefault();
          this.open(target);
        }
        break;
      }
    }
  }

  protected open(destination: NavDestination): void {
    this.dialogRef.close();
    void this.router.navigateByUrl(destination.route);
  }

  protected optionId(index: number): string {
    return `quick-search-option-${index}`;
  }
}
