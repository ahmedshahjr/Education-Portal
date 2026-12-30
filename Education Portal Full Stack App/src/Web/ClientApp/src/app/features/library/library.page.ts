import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatCardModule } from '@angular/material/card';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { debounceTime } from 'rxjs';
import { CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { loadCampusOptions } from '../../shared/components/campus-filter/load-campus-options';
import { DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { CampusesClient, LibraryCatalogDto, LibraryClient, LibraryCopyStatus } from '../../web-api-client';
import { LibraryBookFormComponent } from './library-book-form.component';
import { LibraryCirculationFormsComponent } from './library-circulation-forms.component';
import { LibraryLoansListComponent } from './library-loans-list.component';
import { LibraryRulesFormComponent } from './library-rules-form.component';
import { LibraryTitleDetailComponent } from './library-title-detail.component';
import { LibraryWriteOffFormsComponent } from './library-write-off-forms.component';
import { copyStatusLabel, SEARCH_MAX_LENGTH } from './library.logic';

/**
 * The library (EDP-67): searches the catalogue of the chosen campus and lays out the title detail, the open loans and the forms
 * that work on them. The server checks every rule again; the forms mirror the limits first.
 */
@Component({
  selector: 'app-library-page',
  imports: [
    ReactiveFormsModule,
    MatCardModule,
    MatCheckboxModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    DataTableComponent,
    EmptyStateComponent,
    LibraryBookFormComponent,
    LibraryCirculationFormsComponent,
    LibraryLoansListComponent,
    LibraryRulesFormComponent,
    LibraryTitleDetailComponent,
    LibraryWriteOffFormsComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './library.page.html',
  styleUrl: './library.page.css',
})
export class LibraryPage {
  private readonly library = inject(LibraryClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly formBuilder = inject(FormBuilder);

  readonly campuses = signal<readonly CampusOption[]>([]);
  readonly campusId = signal<string | null>(null);
  readonly catalog = signal<LibraryCatalogDto | null>(null);
  readonly loadError = signal<string | null>(null);
  /** The title whose detail panel is open, or null when the panel is closed. */
  readonly detailId = signal<string | null>(null);

  /** The catalogue filters. Each change reloads the catalogue from the server after a short pause, so typing does not send a request per key. */
  readonly filterForm = this.formBuilder.group({
    search: this.formBuilder.nonNullable.control('', [Validators.maxLength(SEARCH_MAX_LENGTH)]),
    category: this.formBuilder.control<string | null>(null),
    copyStatus: this.formBuilder.control<LibraryCopyStatus | null>(null),
    overdueOnly: this.formBuilder.nonNullable.control(false),
  });

  readonly maxSearch = SEARCH_MAX_LENGTH;
  readonly copyStatuses = [LibraryCopyStatus.Available, LibraryCopyStatus.Issued, LibraryCopyStatus.Lost, LibraryCopyStatus.Damaged];
  readonly copyStatusLabel = copyStatusLabel;

  readonly bookColumns: DataTableColumn<LibraryCatalogDto['books'][number]>[] = [
    { key: 'isbn', header: $localize`:@@library.column.isbn:ISBN`, valueFn: (b) => b.isbn ?? null },
    { key: 'title', header: $localize`:@@library.column.title:Title`, valueFn: (b) => b.title, sortable: true },
    { key: 'author', header: $localize`:@@library.column.author:Author`, valueFn: (b) => b.author, sortable: true },
    { key: 'category', header: $localize`:@@library.column.category:Category`, valueFn: (b) => b.category, sortable: true },
    { key: 'shelf', filter: true, header: $localize`:@@library.column.shelf:Shelf`, valueFn: (b) => b.shelfLocation ?? null },
    { key: 'copies', header: $localize`:@@library.column.copies:Copies`, valueFn: (b) => `${b.availableCopies} / ${b.copies}`, align: 'right' },
  ];

  constructor() {
    loadCampusOptions(this.campusesClient, this.campuses, (id) => this.selectCampus(id));
    this.filterForm.valueChanges.pipe(debounceTime(300), takeUntilDestroyed()).subscribe(() => {
      // A search over the server limit is shown in the field and not sent.
      if (this.filterForm.valid) {
        this.load();
      }
    });
  }

  selectCampus(id: string): void {
    this.campusId.set(id);
    this.load();
  }

  load(): void {
    const campus = this.campusId();
    if (campus === null) {
      return;
    }

    this.loadError.set(null);
    const filters = this.filterForm.getRawValue();
    // An empty filter is left out of the request, so the URL stays the same as before the filters existed.
    this.library
      .getCatalog(
        campus,
        filters.search.trim() || undefined,
        filters.category ?? undefined,
        filters.copyStatus ?? undefined,
        filters.overdueOnly || undefined,
      )
      .subscribe({
        next: (catalog) => {
          this.catalog.set(catalog);
        },
        error: (error: unknown) => this.loadError.set(String(error)),
      });
  }

  /** Opens the detail panel of a title. */
  openBook(book: { readonly id: string }): void {
    this.detailId.set(book.id);
  }

  closeBook(): void {
    this.detailId.set(null);
  }
}
