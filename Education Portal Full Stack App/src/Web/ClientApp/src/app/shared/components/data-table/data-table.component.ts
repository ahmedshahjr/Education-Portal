import { NgTemplateOutlet } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  input,
  model,
  output,
  TemplateRef,
  viewChild,
} from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatPaginator, MatPaginatorModule } from '@angular/material/paginator';
import { MatSelectModule } from '@angular/material/select';
import { MatSort, MatSortModule } from '@angular/material/sort';
import { MatTableDataSource, MatTableModule } from '@angular/material/table';
import { EmptyStateComponent } from '../empty-state/empty-state.component';
import { LoadingStateComponent } from '../loading-state/loading-state.component';
import { FilterBarComponent, FilterChip } from '../filter-bar/filter-bar.component';

/** The context a cell template receives: the row it is drawn for. */
export interface DataTableCellContext<T> {
  readonly $implicit: T;
}

/**
 * One column. A plain column shows `valueFn(row)` or `row[key]`. A column with `cell` draws that template for each row
 * instead, for avatars, badges and icon buttons. Search reads the plain text of every column, so give a templated column
 * a `valueFn` when its text should be searchable.
 */
export interface DataTableColumn<T> {
  readonly key: string;
  readonly header: string;
  readonly align?: 'left' | 'right' | 'center';
  readonly sortable?: boolean;
  /** Keeps the column in view at the end of the row while a wide table scrolls, for row actions. */
  readonly stickyEnd?: boolean;
  /** Renders the cell in an isolated LTR island (for phone numbers, emails, IDs and codes in RTL). */
  readonly ltr?: boolean;
  /**
   * A dropdown on the column's header to tick one or more of its values, for a column with a fixed set of them (a status, a type, a campus).
   * It offers the column's text; pass a function when the cell shows more than the value itself, such as a status with a date.
   */
  readonly filter?: true | ((row: T) => string);
  readonly valueFn?: (row: T) => string | number | null | undefined;
  readonly cell?: TemplateRef<DataTableCellContext<T>>;
}

/** The ticked values of each filtered column, by column key. A column that is missing or has none ticked lets every row through. */
export type DataTableFilters = Readonly<Record<string, readonly string[]>>;

/**
 * The project's table, from the theme's data table (`Theme Angular/src/app/shared/components/data-table`): search, sortable
 * columns, a multi-select filter on the header of columns with fixed values, and pages. Every list of records uses it, so the lists look and behave the same. A row click reports the row.
 */
@Component({
  selector: 'app-data-table',
  imports: [
    NgTemplateOutlet,
    MatButtonModule,
    MatTableModule,
    MatPaginatorModule,
    MatSelectModule,
    MatSortModule,
    FilterBarComponent,
    EmptyStateComponent,
    LoadingStateComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './data-table.component.html',
  styleUrl: './data-table.component.css',
})
export class DataTableComponent<T extends object> {
  readonly data = input.required<readonly T[]>();
  readonly columns = input.required<readonly DataTableColumn<T>[]>();
  readonly searchable = input<boolean>(true);
  readonly searchPlaceholder = input<string>($localize`:@@dataTable.search:Search records...`);
  /** Narrower cells, for a list with many columns. */
  readonly dense = input<boolean>(false);
  readonly paginated = input<boolean>(true);
  readonly pageSize = input<number>(10);
  readonly loading = input<boolean>(false);
  readonly emptyTitle = input<string>($localize`:@@dataTable.empty:No matching rows`);
  readonly emptyDescription = input<string>($localize`:@@dataTable.emptyHint:Adjust your search or filter to see results.`);

  readonly searchTerm = model<string>('');
  /** What is ticked in the column headers. Bind it to open a list already filtered. */
  readonly columnFilters = model<DataTableFilters>({});
  readonly rowClick = output<T>();

  protected readonly clearSearchLabel = $localize`:@@dataTable.clearSearch:Clear search`;

  protected readonly paginator = viewChild(MatPaginator);
  protected readonly sort = viewChild(MatSort);

  protected readonly dataSource = new MatTableDataSource<T>([]);
  protected readonly displayedColumnKeys = computed(() => this.columns().map((c) => c.key));

  /** The columns that have something ticked. */
  private readonly activeFilters = computed(() => this.columns().filter((column) => column.filter && this.chosen(column.key).length > 0));
  protected readonly filtering = computed(() => this.activeFilters().length > 0);
  protected readonly activeFilterChips = computed<readonly FilterChip[]>(() =>
    this.activeFilters().map((column) => ({
      key: column.key,
      label: column.header,
      value: this.chosen(column.key).join(', '),
    })),
  );

  /** The values each filtered column offers: those of the rows, and a ticked one that no row has any more, so it can be unticked. */
  protected readonly filterOptions = computed<DataTableFilters>(() =>
    Object.fromEntries(
      this.columns()
        .filter((column) => column.filter)
        .map((column) => [
          column.key,
          [...new Set([...this.data().map((row) => this.filterValue(column, row)), ...this.chosen(column.key)])].sort((a, b) =>
            a.localeCompare(b, undefined, { numeric: true }),
          ),
        ]),
    ),
  );

  /** The rows the search and the column filters let through, in the order given. */
  protected readonly visibleRows = computed(() => {
    const term = this.searchTerm().trim().toLowerCase();
    const filters = this.activeFilters();
    return this.data().filter(
      (row) =>
        filters.every((column) => this.chosen(column.key).includes(this.filterValue(column, row))) &&
        (term === '' || this.searchText(row).includes(term)),
    );
  });

  constructor() {
    effect(() => {
      this.dataSource.data = [...this.visibleRows()];
    });

    // The table and its paginator are drawn only once there are rows, so they are attached when they appear.
    effect(() => {
      this.dataSource.paginator = this.paginated() ? (this.paginator() ?? null) : null;
    });
    effect(() => {
      this.dataSource.sort = this.sort() ?? null;
    });

    this.dataSource.sortingDataAccessor = (row, id) => {
      const column = this.columns().find((c) => c.key === id);
      if (!column) {
        return '';
      }
      const value = column.valueFn ? column.valueFn(row) : (row as Record<string, unknown>)[id];
      return typeof value === 'number' ? value : String(value ?? '').toLowerCase();
    };
  }

  protected chosen(key: string): readonly string[] {
    return this.columnFilters()[key] ?? [];
  }

  protected choose(key: string, values: readonly string[]): void {
    this.columnFilters.update((filters) => ({ ...filters, [key]: values }));
  }

  protected clearFilters(): void {
    this.columnFilters.set({});
  }

  protected removeColumnFilter(key: string): void {
    this.columnFilters.update((filters) => {
      const next = { ...filters };
      delete next[key];
      return next;
    });
  }

  protected clearFiltersAndSearch(): void {
    this.clearFilters();
    this.searchTerm.set('');
  }

  protected filterLabel(column: DataTableColumn<T>): string {
    return $localize`:@@dataTable.filterBy:Filter by ${column.header}:column:`;
  }

  private filterValue(column: DataTableColumn<T>, row: T): string {
    return typeof column.filter === 'function' ? column.filter(row) : this.cellText(column, row);
  }

  protected isLtrValue(value: string): boolean {
    if (!value) return false;
    return /^\+[\d\s()-]{6,}$/.test(value) || /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(value);
  }

  protected cellText(column: DataTableColumn<T>, row: T): string {
    const value = column.valueFn ? column.valueFn(row) : (row as Record<string, unknown>)[column.key];
    return value === null || value === undefined ? '' : String(value);
  }

  private searchText(row: T): string {
    return this.columns()
      .map((column) => this.cellText(column, row))
      .join(' ')
      .toLowerCase();
  }
}
