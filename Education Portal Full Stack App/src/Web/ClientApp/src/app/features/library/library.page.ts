import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { loadCampusOptions } from '../../shared/components/campus-filter/load-campus-options';
import { ToastService } from '../../shared/services/toast.service';
import {
  AddLibraryBookCommand,
  CampusesClient,
  IssueLibraryLoanCommand,
  LibraryBorrowerType,
  LibraryCatalogDto,
  LibraryClient,
  LibraryLoanDto,
  ReturnLibraryLoanCommand,
  SettleLibraryFineCommand,
  UpdateLibrarySettingsCommand,
  WriteOffLibraryLoanCommand,
} from '../../web-api-client';
import {
  AUTHOR_MAX_LENGTH,
  BARCODE_MAX_LENGTH,
  RULE_MAX_DAILY_FINE,
  RULE_MAX_FINE_CAP,
  RULE_MAX_LOAN_DAYS,
  REASON_MAX_LENGTH,
  RULE_MAX_LOANS,
  borrowerTypeLabel,
  CATEGORY_MAX_LENGTH,
  parseBarcodes,
  SHELF_MAX_LENGTH,
  TITLE_MAX_LENGTH,
} from './library.logic';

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

  readonly campuses = signal<readonly CampusOption[]>([]);
  readonly campusId = signal<string | null>(null);
  readonly catalog = signal<LibraryCatalogDto | null>(null);
  readonly loadError = signal<string | null>(null);
  readonly saving = signal(false);

  readonly bookColumns: DataTableColumn<LibraryCatalogDto['books'][number]>[] = [
    { key: 'title', header: $localize`:@@library.column.title:Title`, valueFn: (b) => b.title, sortable: true },
    { key: 'author', header: $localize`:@@library.column.author:Author`, valueFn: (b) => b.author, sortable: true },
    { key: 'category', header: $localize`:@@library.column.category:Category`, valueFn: (b) => b.category, sortable: true },
    { key: 'shelf', header: $localize`:@@library.column.shelf:Shelf`, valueFn: (b) => b.shelfLocation ?? null },
    { key: 'copies', header: $localize`:@@library.column.copies:Copies`, valueFn: (b) => `${b.availableCopies} / ${b.copies}`, align: 'right' },
  ];

  readonly loanColumns: DataTableColumn<LibraryLoanDto>[] = [
    { key: 'barcode', header: $localize`:@@library.column.barcode:Barcode`, valueFn: (l) => l.barcode },
    { key: 'title', header: $localize`:@@library.column.loanTitle:Title`, valueFn: (l) => l.title },
    { key: 'borrower', header: $localize`:@@library.column.borrower:Borrower`, valueFn: (l) => `${l.borrowerName} (${borrowerTypeLabel(l.borrowerType)})` },
    { key: 'due', header: $localize`:@@library.column.due:Due`, valueFn: (l) => l.dueDate.toString() },
    { key: 'overdue', header: $localize`:@@library.column.overdue:Overdue days`, valueFn: (l) => l.overdueDays, align: 'right' },
    { key: 'fine', header: $localize`:@@library.column.fine:Fine so far`, valueFn: (l) => l.accruedFine, align: 'right' },
  ];

  readonly addForm = this.formBuilder.nonNullable.group({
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

  readonly maxBarcode = BARCODE_MAX_LENGTH;
  readonly maxReason = REASON_MAX_LENGTH;
  readonly maxTitle = TITLE_MAX_LENGTH;
  readonly maxAuthor = AUTHOR_MAX_LENGTH;
  readonly maxCategory = CATEGORY_MAX_LENGTH;
  readonly maxShelf = SHELF_MAX_LENGTH;
  readonly borrowerTypes = [LibraryBorrowerType.Student, LibraryBorrowerType.Staff];
  readonly borrowerTypeLabel = borrowerTypeLabel;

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
    this.load();
  }

  load(): void {
    const campus = this.campusId();
    if (campus === null) {
      return;
    }

    this.loadError.set(null);
    this.library.getCatalog(campus).subscribe({
      next: (catalog) => this.catalog.set(catalog),
      error: (error: unknown) => this.loadError.set(String(error)),
    });
  }

  addBook(): void {
    const campus = this.campusId();
    const barcodes = parseBarcodes(this.addForm.controls.barcodes.value);
    if (campus === null || this.addForm.invalid || barcodes.length === 0) {
      this.addForm.markAllAsTouched();
      return;
    }

    const value = this.addForm.getRawValue();
    this.saving.set(true);
    this.library
      .addBook(new AddLibraryBookCommand({ campusId: campus, title: value.title, author: value.author, category: value.category, shelfLocation: value.shelfLocation || undefined, replacementCost: value.replacementCost, barcodes }))
      .subscribe({
        next: () => {
          this.saving.set(false);
          this.addForm.reset({ title: '', author: '', category: '', shelfLocation: '', replacementCost: 0, barcodes: '' });
          this.toast.success($localize`:@@library.added:The title and its copies are added.`);
          this.load();
        },
        error: (error: unknown) => {
          this.saving.set(false);
          this.toast.error(error);
        },
      });
  }

  issue(): void {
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
          this.issueForm.reset({ barcode: '', borrowerId: '', borrowerType: LibraryBorrowerType.Student });
          this.toast.success($localize`:@@library.issuedLoan:The copy is lent.`);
          this.load();
        },
        error: (error: unknown) => {
          this.saving.set(false);
          this.toast.error(error);
        },
      });
  }

  returnCopy(): void {
    const campus = this.campusId();
    if (campus === null || this.returnForm.invalid) {
      this.returnForm.markAllAsTouched();
      return;
    }

    this.saving.set(true);
    this.library.returnLoan(new ReturnLibraryLoanCommand({ campusId: campus, barcode: this.returnForm.getRawValue().barcode })).subscribe({
      next: (fine) => {
        this.saving.set(false);
        this.returnForm.reset({ barcode: '' });
        this.toast.success(fine > 0 ? $localize`:@@library.returnedFine:The copy is back. A fine of ${fine}:fine: is charged.` : $localize`:@@library.returned:The copy is back.`);
        this.load();
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.toast.error(error);
      },
    });
  }

  settleFine(): void {
    const campus = this.campusId();
    if (campus === null || this.settleForm.invalid) {
      this.settleForm.markAllAsTouched();
      return;
    }

    this.saving.set(true);
    this.library.settleFine(new SettleLibraryFineCommand({ campusId: campus, barcode: this.settleForm.getRawValue().barcode })).subscribe({
      next: (amount) => {
        this.saving.set(false);
        this.settleForm.reset({ barcode: '' });
        this.toast.success($localize`:@@library.fineSettled:The fine of ${amount}:amount: is paid.`);
        this.load();
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.toast.error(error);
      },
    });
  }

  closeLostLoan(): void {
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
        this.lostForm.reset({ barcode: '', reason: '' });
        this.toast.success($localize`:@@library.lostClosed:The copy is written off. A charge of ${charge}:charge: is raised.`);
        this.load();
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.toast.error(error);
      },
    });
  }
}
