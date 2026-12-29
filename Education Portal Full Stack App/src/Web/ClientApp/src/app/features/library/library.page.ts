import { ChangeDetectionStrategy, Component, computed, inject, signal, TemplateRef, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, FormGroupDirective, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatDialog } from '@angular/material/dialog';
import { debounceTime, filter } from 'rxjs';
import { ConfirmDialogComponent, ConfirmDialogData } from '../../shared/components/confirm-dialog/confirm-dialog.component';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { loadCampusOptions } from '../../shared/components/campus-filter/load-campus-options';
import { ToastService } from '../../shared/services/toast.service';
import {
  AddLibraryBookCommand,
  CampusesClient,
  IssueLibraryLoanCommand,
  LibraryBookDetailDto,
  LibraryBorrowerDto,
  LibraryBorrowerType,
  LibraryCatalogDto,
  LibraryClient,
  LibraryCopyStatus,
  LibraryCopyDto,
  LibraryCirculationEntryDto,
  LibraryLoanDto,
  LibraryLoanStatus,
  RemoveLibraryCopyCommand,
  ReturnLibraryLoanCommand,
  SettleLibraryFineCommand,
  UpdateLibrarySettingsCommand,
  WriteOffLibraryCopyCommand,
  WriteOffLibraryLoanCommand,
} from '../../web-api-client';
import {
  AUTHOR_MAX_LENGTH,
  BARCODE_MAX_LENGTH,
  RULE_MAX_DAILY_FINE,
  SEARCH_MAX_LENGTH,
  copyStatusLabel,
  loanStatusLabel,
  RULE_MAX_FINE_CAP,
  RULE_MAX_LOAN_DAYS,
  REASON_MAX_LENGTH,
  RULE_MAX_LOANS,
  borrowerTypeLabel,
  calendarDateText,
  CATEGORY_MAX_LENGTH,
  ISBN_MAX_LENGTH,
  parseBarcodes,
  SHELF_MAX_LENGTH,
  TITLE_MAX_LENGTH,
} from './library.logic';

/** The text shown in the history for a loan that is still open. */
const openLoanLabel = $localize`:@@library.openLoan:On loan`;

/**
 * Clears a sent form. Resetting through the form directive also clears its submitted state, so the emptied required fields do not
 * show as errors next to the success message.
 */
/** A library amount in the school's currency (EDP-20). Without a country, the amount has no currency code, only its decimals. */
function moneyText(amount: number, currency: { currencyCode?: string | null; currencyDecimals: number } | null): string {
  const text = amount.toFixed(currency?.currencyDecimals ?? 2);
  return currency?.currencyCode ? `${currency.currencyCode} ${text}` : text;
}

function resetForm(form: { reset(value: object): void }, directive: FormGroupDirective | undefined, value: object): void {
  if (directive) {
    directive.resetForm(value);
  } else {
    form.reset(value);
  }
}

/**
 * The library (EDP-67): the catalogue of a campus with its copies, the open loans with their overdue days and the fine so far, and
 * three forms: add a title with its copies, lend a copy and take a copy back. The server checks every rule again; the forms mirror
 * the limits first.
 */
@Component({
  selector: 'app-library-page',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatCheckboxModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    DataTableComponent,
    EmptyStateComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './library.page.html',
  styleUrl: './library.page.css',
})
export class LibraryPage {
  private readonly library = inject(LibraryClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly formBuilder = inject(FormBuilder);
  private readonly toast = inject(ToastService);
  private readonly dialog = inject(MatDialog);

  readonly campuses = signal<readonly CampusOption[]>([]);
  readonly campusId = signal<string | null>(null);
  readonly catalog = signal<LibraryCatalogDto | null>(null);
  protected readonly moneyText = moneyText;
  /** The people the lending form offers: the students or the staff of the chosen campus. Null until the list is loaded. */
  readonly borrowers = signal<readonly LibraryBorrowerDto[] | null>(null);
  readonly loadError = signal<string | null>(null);
  readonly saving = signal(false);

  /** The title whose detail panel is open (its copies and circulation history), or null when the panel is closed. */
  readonly detailId = signal<string | null>(null);
  readonly bookDetail = signal<LibraryBookDetailDto | null>(null);
  readonly detailError = signal<string | null>(null);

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

  /** The "Remove" button of each copy row, from the template. */
  private readonly removeCopyCell = viewChild<TemplateRef<DataTableCellContext<LibraryCopyDto>>>('removeCopyCell');

  readonly copyColumns = computed<DataTableColumn<LibraryCopyDto>[]>(() => [
    { key: 'barcode', header: $localize`:@@library.column.barcode:Barcode`, valueFn: (c) => c.barcode },
    { key: 'status', header: $localize`:@@library.column.copyStatus:Status`, valueFn: (c) => copyStatusLabel(c.status) },
    { key: 'holder', header: $localize`:@@library.column.holder:Current holder`, valueFn: (c) => (c.holderName ? `${c.holderName} (${borrowerTypeLabel(c.holderType ?? LibraryBorrowerType.Student)})` : null) },
    { key: 'due', header: $localize`:@@library.column.due:Due`, valueFn: (c) => calendarDateText(c.dueDate) },
    { key: 'writeOff', header: $localize`:@@library.column.writeOffReason:Write-off reason`, valueFn: (c) => c.writeOffReason ?? null },
    { key: 'remove', header: $localize`:@@library.column.action:Action`, sortable: false, cell: this.removeCopyCell() },
  ]);

  readonly historyColumns: DataTableColumn<LibraryCirculationEntryDto>[] = [
    { key: 'barcode', header: $localize`:@@library.column.barcode:Barcode`, valueFn: (h) => h.barcode },
    { key: 'borrower', header: $localize`:@@library.column.borrower:Borrower`, valueFn: (h) => `${h.borrowerName} (${borrowerTypeLabel(h.borrowerType)})` },
    { key: 'issued', header: $localize`:@@library.column.issued:Issued`, valueFn: (h) => calendarDateText(h.issueDate) },
    { key: 'historyDue', header: $localize`:@@library.column.due:Due`, valueFn: (h) => calendarDateText(h.dueDate) },
    { key: 'returned', header: $localize`:@@library.column.returned:Returned`, valueFn: (h) => calendarDateText(h.returnDate) ?? openLoanLabel },
    { key: 'historyFine', header: $localize`:@@library.column.fine:Fine so far`, valueFn: (h) => moneyText(h.fineAmount, this.bookDetail()), align: 'right' },
  ];

  /** The status badge of an open loan. Its template is read after the view is created, so the loan columns are computed. */
  private readonly loanStatusCell = viewChild.required<TemplateRef<DataTableCellContext<LibraryLoanDto>>>('loanStatusCell');

  readonly bookColumns: DataTableColumn<LibraryCatalogDto['books'][number]>[] = [
    { key: 'isbn', header: $localize`:@@library.column.isbn:ISBN`, valueFn: (b) => b.isbn ?? null },
    { key: 'title', header: $localize`:@@library.column.title:Title`, valueFn: (b) => b.title, sortable: true },
    { key: 'author', header: $localize`:@@library.column.author:Author`, valueFn: (b) => b.author, sortable: true },
    { key: 'category', header: $localize`:@@library.column.category:Category`, valueFn: (b) => b.category, sortable: true },
    { key: 'shelf', header: $localize`:@@library.column.shelf:Shelf`, valueFn: (b) => b.shelfLocation ?? null },
    { key: 'copies', header: $localize`:@@library.column.copies:Copies`, valueFn: (b) => `${b.availableCopies} / ${b.copies}`, align: 'right' },
  ];

  readonly loanColumns = computed<DataTableColumn<LibraryLoanDto>[]>(() => [
    { key: 'barcode', header: $localize`:@@library.column.barcode:Barcode`, valueFn: (l) => l.barcode },
    { key: 'title', header: $localize`:@@library.column.loanTitle:Title`, valueFn: (l) => l.title },
    { key: 'borrower', header: $localize`:@@library.column.borrower:Borrower`, valueFn: (l) => `${l.borrowerName} (${borrowerTypeLabel(l.borrowerType)})` },
    { key: 'issued', header: $localize`:@@library.column.issued:Issued`, valueFn: (l) => calendarDateText(l.issueDate) },
    { key: 'due', header: $localize`:@@library.column.due:Due`, valueFn: (l) => calendarDateText(l.dueDate) },
    { key: 'overdue', header: $localize`:@@library.column.overdue:Overdue days`, valueFn: (l) => l.overdueDays, align: 'right' },
    { key: 'fine', header: $localize`:@@library.column.fine:Fine so far`, valueFn: (l) => moneyText(l.accruedFine, this.catalog()), align: 'right' },
    { key: 'status', header: $localize`:@@library.column.loanStatus:Status`, valueFn: (l) => loanStatusLabel(l.status), cell: this.loanStatusCell() },
  ]);

  readonly addForm = this.formBuilder.nonNullable.group({
    isbn: ['', [Validators.maxLength(ISBN_MAX_LENGTH)]],
    title: ['', [Validators.required, Validators.maxLength(TITLE_MAX_LENGTH)]],
    author: ['', [Validators.required, Validators.maxLength(AUTHOR_MAX_LENGTH)]],
    category: ['', [Validators.required, Validators.maxLength(CATEGORY_MAX_LENGTH)]],
    shelfLocation: ['', [Validators.maxLength(SHELF_MAX_LENGTH)]],
    replacementCost: [0, [Validators.required, Validators.min(0)]],
    barcodes: ['', [Validators.required]],
  });

  readonly issueForm = this.formBuilder.nonNullable.group({
    barcode: ['', [Validators.required, Validators.maxLength(BARCODE_MAX_LENGTH)]],
    borrowerId: ['', Validators.required],
    borrowerType: [LibraryBorrowerType.Student, Validators.required],
  });

  readonly returnForm = this.formBuilder.nonNullable.group({
    barcode: ['', [Validators.required, Validators.maxLength(BARCODE_MAX_LENGTH)]],
  });

  /** The counter form: the barcode of a returned copy whose overdue fine is paid now. */
  readonly settleForm = this.formBuilder.nonNullable.group({
    barcode: ['', [Validators.required, Validators.maxLength(BARCODE_MAX_LENGTH)]],
  });

  /** The form that closes a loan whose copy the borrower reported lost. The reason is mandatory, so a blank one is refused. */
  readonly lostForm = this.formBuilder.nonNullable.group({
    barcode: ['', [Validators.required, Validators.maxLength(BARCODE_MAX_LENGTH)]],
    reason: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(REASON_MAX_LENGTH)]],
  });

  /** The form that writes off a copy on the shelf as lost or damaged. A copy on loan is closed with the lost-loan form instead. */
  readonly copyWriteOffForm = this.formBuilder.nonNullable.group({
    barcode: ['', [Validators.required, Validators.maxLength(BARCODE_MAX_LENGTH)]],
    status: [LibraryCopyStatus.Damaged, Validators.required],
    reason: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(REASON_MAX_LENGTH)]],
  });

  readonly writeOffStatuses = [LibraryCopyStatus.Damaged, LibraryCopyStatus.Lost];
  readonly maxIsbn = ISBN_MAX_LENGTH;
  readonly maxBarcode = BARCODE_MAX_LENGTH;
  readonly maxReason = REASON_MAX_LENGTH;
  readonly maxTitle = TITLE_MAX_LENGTH;
  readonly maxAuthor = AUTHOR_MAX_LENGTH;
  readonly maxCategory = CATEGORY_MAX_LENGTH;
  readonly maxShelf = SHELF_MAX_LENGTH;
  readonly borrowerTypes = [LibraryBorrowerType.Student, LibraryBorrowerType.Staff];
  readonly borrowerTypeLabel = borrowerTypeLabel;
  readonly loanStatusLabel = loanStatusLabel;
  readonly overdueStatus = LibraryLoanStatus.Overdue;

  /** The school's circulation rules. The limits are the server's, so a value out of range is shown in the field. */
  readonly rulesForm = this.formBuilder.nonNullable.group({
    maxStudentLoans: [2, [Validators.required, Validators.min(1), Validators.max(RULE_MAX_LOANS)]],
    maxStaffLoans: [5, [Validators.required, Validators.min(1), Validators.max(RULE_MAX_LOANS)]],
    loanDays: [14, [Validators.required, Validators.min(1), Validators.max(RULE_MAX_LOAN_DAYS)]],
    dailyFine: [1, [Validators.required, Validators.min(0), Validators.max(RULE_MAX_DAILY_FINE)]],
    fineCap: [20, [Validators.required, Validators.min(0), Validators.max(RULE_MAX_FINE_CAP)]],
  });

  constructor() {
    loadCampusOptions(this.campusesClient, this.campuses, (id) => this.selectCampus(id));
    this.loadRules();
    this.issueForm.controls.borrowerType.valueChanges.pipe(takeUntilDestroyed()).subscribe(() => this.clearBorrowers());
    this.filterForm.valueChanges.pipe(debounceTime(300), takeUntilDestroyed()).subscribe(() => {
      // A search over the server limit is shown in the field and not sent.
      if (this.filterForm.valid) {
        this.load();
      }
    });
  }

  protected loadRules(): void {
    this.library.getSettings().subscribe({
      next: (rules) => this.rulesForm.reset({ maxStudentLoans: rules.maxStudentLoans, maxStaffLoans: rules.maxStaffLoans, loanDays: rules.loanDays, dailyFine: rules.dailyFine, fineCap: rules.fineCap }),
      error: (error: unknown) => this.toast.error(error),
    });
  }

  saveRules(): void {
    if (this.rulesForm.invalid) {
      this.rulesForm.markAllAsTouched();
      return;
    }

    const value = this.rulesForm.getRawValue();
    this.saving.set(true);
    this.library.updateSettings(new UpdateLibrarySettingsCommand(value)).subscribe({
      next: () => {
        this.saving.set(false);
        this.toast.success($localize`:@@library.rulesSaved:The library rules are saved.`);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.toast.error(error);
      },
    });
  }

  selectCampus(id: string): void {
    this.campusId.set(id);
    this.clearBorrowers();
    this.load();
  }

  /** Loads the borrowers when the list is opened, so it is only asked for by someone who is lending. */
  loadBorrowers(): void {
    const campus = this.campusId();
    if (campus === null) {
      return;
    }

    const type = this.issueForm.controls.borrowerType.value;
    this.library.getBorrowers(campus, type).subscribe({
      next: (people) => {
        // An answer for a campus or borrower type that is no longer chosen is dropped.
        if (campus === this.campusId() && type === this.issueForm.controls.borrowerType.value) {
          this.borrowers.set(people);
        }
      },
      error: (error: unknown) => this.toast.error(error),
    });
  }

  private clearBorrowers(): void {
    this.borrowers.set(null);
    this.issueForm.controls.borrowerId.setValue('');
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
          const open = this.detailId();
          if (open !== null) {
            this.loadBook(open);
          }
        },
        error: (error: unknown) => this.loadError.set(String(error)),
      });
  }

  /** Opens the detail panel of a title: its copies with their holders and its circulation history. */
  openBook(book: { readonly id: string }): void {
    this.detailId.set(book.id);
    this.loadBook(book.id);
  }

  closeBook(): void {
    this.detailId.set(null);
    this.bookDetail.set(null);
    this.detailError.set(null);
  }

  /** Removes a copy entered by mistake, after a confirmation. The server keeps a copy that was ever lent. */
  removeCopy(copy: LibraryCopyDto): void {
    const campus = this.campusId();
    if (campus === null) {
      return;
    }

    this.confirmRemoval($localize`:@@library.removeCopyMessage:The copy ${copy.barcode}:barcode: is removed from the catalogue.`, () =>
      this.library.removeCopy(new RemoveLibraryCopyCommand({ campusId: campus, barcode: copy.barcode })).subscribe({
        next: () => {
          this.toast.success($localize`:@@library.copyRemoved:The copy is removed.`);
          this.load();
        },
        error: (error: unknown) => this.toast.error(error),
      }),
    );
  }

  /** Removes the open title and its copies, after a confirmation. The server keeps a title that was ever lent. */
  removeBook(book: { readonly id: string; readonly title: string }): void {
    this.confirmRemoval($localize`:@@library.removeBookMessage:The title ${book.title}:title: and its copies are removed from the catalogue.`, () =>
      this.library.removeBook(book.id).subscribe({
        next: () => {
          this.toast.success($localize`:@@library.bookRemoved:The title is removed.`);
          this.closeBook();
          this.load();
        },
        error: (error: unknown) => this.toast.error(error),
      }),
    );
  }

  private confirmRemoval(message: string, remove: () => void): void {
    const data: ConfirmDialogData = {
      title: $localize`:@@library.removeTitle:Remove from the catalogue?`,
      message,
      confirmLabel: $localize`:@@library.removeConfirm:Remove`,
    };
    this.dialog
      .open(ConfirmDialogComponent, { data })
      .afterClosed()
      .pipe(filter((confirmed) => confirmed === true))
      .subscribe(() => remove());
  }

  private loadBook(id: string): void {
    this.detailError.set(null);
    this.library.getBook(id).subscribe({
      next: (detail) => this.bookDetail.set(detail),
      error: (error: unknown) => this.detailError.set(String(error)),
    });
  }

  addBook(formDirective?: FormGroupDirective): void {
    const campus = this.campusId();
    const barcodes = parseBarcodes(this.addForm.controls.barcodes.value);
    if (campus === null || this.addForm.invalid || barcodes.length === 0) {
      this.addForm.markAllAsTouched();
      return;
    }

    const value = this.addForm.getRawValue();
    this.saving.set(true);
    this.library
      .addBook(new AddLibraryBookCommand({ campusId: campus, isbn: value.isbn.trim() || undefined, title: value.title, author: value.author, category: value.category, shelfLocation: value.shelfLocation || undefined, replacementCost: value.replacementCost, barcodes }))
      .subscribe({
        next: () => {
          this.saving.set(false);
          resetForm(this.addForm, formDirective, { isbn: '', title: '', author: '', category: '', shelfLocation: '', replacementCost: 0, barcodes: '' });
          this.toast.success($localize`:@@library.added:The title and its copies are added.`);
          this.load();
        },
        error: (error: unknown) => {
          this.saving.set(false);
          this.toast.error(error);
        },
      });
  }

  issue(formDirective?: FormGroupDirective): void {
    const campus = this.campusId();
    if (campus === null || this.issueForm.invalid) {
      this.issueForm.markAllAsTouched();
      return;
    }

    const value = this.issueForm.getRawValue();
    this.saving.set(true);
    this.library
      .issueLoan(new IssueLibraryLoanCommand({ campusId: campus, barcode: value.barcode, borrowerId: value.borrowerId, borrowerType: value.borrowerType }))
      .subscribe({
        next: () => {
          this.saving.set(false);
          resetForm(this.issueForm, formDirective, { barcode: '', borrowerId: '', borrowerType: LibraryBorrowerType.Student });
          this.toast.success($localize`:@@library.issuedLoan:The copy is lent.`);
          this.load();
        },
        error: (error: unknown) => {
          this.saving.set(false);
          this.toast.error(error);
        },
      });
  }

  returnCopy(formDirective?: FormGroupDirective): void {
    const campus = this.campusId();
    if (campus === null || this.returnForm.invalid) {
      this.returnForm.markAllAsTouched();
      return;
    }

    this.saving.set(true);
    this.library.returnLoan(new ReturnLibraryLoanCommand({ campusId: campus, barcode: this.returnForm.getRawValue().barcode })).subscribe({
      next: (fine) => {
        this.saving.set(false);
        resetForm(this.returnForm, formDirective, { barcode: '' });
        this.toast.success(fine > 0 ? $localize`:@@library.returnedFine:The copy is back. A fine of ${fine}:fine: is charged.` : $localize`:@@library.returned:The copy is back.`);
        this.load();
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.toast.error(error);
      },
    });
  }

  settleFine(formDirective?: FormGroupDirective): void {
    const campus = this.campusId();
    if (campus === null || this.settleForm.invalid) {
      this.settleForm.markAllAsTouched();
      return;
    }

    this.saving.set(true);
    this.library.settleFine(new SettleLibraryFineCommand({ campusId: campus, barcode: this.settleForm.getRawValue().barcode })).subscribe({
      next: (amount) => {
        this.saving.set(false);
        resetForm(this.settleForm, formDirective, { barcode: '' });
        this.toast.success($localize`:@@library.fineSettled:The fine of ${amount}:amount: is paid.`);
        this.load();
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.toast.error(error);
      },
    });
  }

  closeLostLoan(formDirective?: FormGroupDirective): void {
    const campus = this.campusId();
    if (campus === null || this.lostForm.invalid) {
      this.lostForm.markAllAsTouched();
      return;
    }

    const value = this.lostForm.getRawValue();
    this.saving.set(true);
    this.library.writeOffLoan(new WriteOffLibraryLoanCommand({ campusId: campus, barcode: value.barcode, reason: value.reason })).subscribe({
      next: (charge) => {
        this.saving.set(false);
        resetForm(this.lostForm, formDirective, { barcode: '', reason: '' });
        this.toast.success($localize`:@@library.lostClosed:The copy is written off. A charge of ${charge}:charge: is raised.`);
        this.load();
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.toast.error(error);
      },
    });
  }

  writeOffCopy(formDirective?: FormGroupDirective): void {
    const campus = this.campusId();
    if (campus === null || this.copyWriteOffForm.invalid) {
      this.copyWriteOffForm.markAllAsTouched();
      return;
    }

    const value = this.copyWriteOffForm.getRawValue();
    this.saving.set(true);
    this.library.writeOff(new WriteOffLibraryCopyCommand({ campusId: campus, barcode: value.barcode, status: value.status, reason: value.reason })).subscribe({
      next: () => {
        this.saving.set(false);
        resetForm(this.copyWriteOffForm, formDirective, { barcode: '', status: LibraryCopyStatus.Damaged, reason: '' });
        this.toast.success($localize`:@@library.copyWrittenOff:The copy is written off.`);
        this.load();
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.toast.error(error);
      },
    });
  }
}
