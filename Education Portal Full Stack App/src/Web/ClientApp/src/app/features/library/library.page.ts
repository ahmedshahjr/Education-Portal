import { LibraryBookFormPage } from './library-book-form.page';
import { ComponentType } from '@angular/cdk/portal';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { debounceTime } from 'rxjs';
import { MODULE_CODES } from '../../core/modules/modules.service';
import { CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { loadCampusOptions } from '../../shared/components/campus-filter/load-campus-options';
import { DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { FORM_DIALOG, SIDE_DRAWER_DIALOG } from '../../shared/components/entity-form/form-dialog.component';
import { HasRightDirective } from '../../shared/directives/has-right.directive';
import { AccessRight, CampusesClient, LibraryCatalogDto, LibraryClient, LibraryCopyStatus } from '../../web-api-client';
import { LendCopyDialog } from './lend-copy.dialog';
import { LibraryLoansListComponent } from './library-loans-list.component';
import { LibraryRulesDialog } from './library-rules.dialog';
import { LibraryTitleDetailComponent } from './library-title-detail.component';
import { copyStatusLabel, SEARCH_MAX_LENGTH } from './library.logic';
import { LoanBarcodeData, LoanBarcodeDialog } from './loan-barcode.dialog';
import { WriteOffCopyData, WriteOffCopyDialog } from './write-off-copy.dialog';
import { CreateFabComponent } from '../../shared/components/create-fab/create-fab.component';

/**
 * The library (EDP-67): searches the catalogue of the chosen campus and lays out the title detail and the open loans.
 * Each change opens its own dialog, and a new title its own page. The server checks every rule again.
 */
@Component({
  selector: 'app-library-page',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    MatButtonModule,
    MatCardModule,
    MatCheckboxModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    DataTableComponent,
    EmptyStateComponent,
    HasRightDirective,
    LibraryLoansListComponent,
    LibraryTitleDetailComponent,
    CreateFabComponent,],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './library.page.html',
  styleUrl: './library.page.css',
})
export class LibraryPage {
  protected readonly fabModule = MODULE_CODES.library;
  private readonly library = inject(LibraryClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly formBuilder = inject(FormBuilder);
  private readonly dialog = inject(MatDialog);

  protected readonly moduleLibrary = MODULE_CODES.library;
  protected readonly rightCreate = AccessRight.Create;
  protected readonly rightEdit = AccessRight.Edit;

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
    loadCampusOptions(this.campusesClient, this.campuses, (id) => this.selectCampus(id), inject(ActivatedRoute).snapshot.queryParamMap.get('campusId'));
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

  protected lend(): void {
    this.change(LendCopyDialog, { campusId: this.campusId()! });
  }

  /** Takes a copy back: the copy of a loan, or any copy when `barcode` is empty. */
  protected takeBack(barcode: string): void {
    this.change<LoanBarcodeData>(LoanBarcodeDialog, { kind: 'return', campusId: this.campusId()!, barcode });
  }

  protected settleFine(): void {
    this.change<LoanBarcodeData>(LoanBarcodeDialog, { kind: 'settleFine', campusId: this.campusId()!, barcode: '' });
  }

  protected writeOff(barcode: string, onLoan: boolean): void {
    this.change<WriteOffCopyData>(WriteOffCopyDialog, { campusId: this.campusId()!, barcode, onLoan });
  }

  protected editRules(): void {
    this.change(LibraryRulesDialog, null);
  }

  /** Opens a form and reads the catalogue again when it was saved. */
  private change<D>(form: ComponentType<unknown>, data: D): void {
    this.dialog
      .open<unknown, D, boolean>(form, { ...FORM_DIALOG, data })
      .afterClosed()
      .subscribe((saved) => {
        if (saved) {
          this.load();
        }
      });
  }

  /** Opens the detail panel of a title. */
  openBook(book: { readonly id: string }): void {
    this.detailId.set(book.id);
  }

  closeBook(): void {
    this.detailId.set(null);
  }

  protected openBookForm(event: MouseEvent): void {
    if (event.ctrlKey || event.metaKey || event.shiftKey || event.button !== 0) {
      return;
    }
    event.preventDefault();
    this.dialog
      .open<LibraryBookFormPage, { campusId?: string | null }, boolean>(LibraryBookFormPage, {
        ...SIDE_DRAWER_DIALOG,
        data: { campusId: this.campusId() },
      })
      .afterClosed()
      .subscribe((saved) => {
        if (saved) {
          this.load();
        }
      });
  }
}
