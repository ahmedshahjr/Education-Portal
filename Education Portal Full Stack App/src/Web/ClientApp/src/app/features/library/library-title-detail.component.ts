import { ChangeDetectionStrategy, Component, computed, effect, inject, input, output, signal, TemplateRef, untracked, viewChild } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { filter } from 'rxjs';
import { ConfirmDialogData } from '../../shared/components/confirm-dialog/confirm-dialog.component';
import { ConfirmationService } from '../../shared/components/confirm-dialog/confirmation.service';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { MODULE_CODES } from '../../core/modules/modules.service';
import { HasRightDirective } from '../../shared/directives/has-right.directive';
import { ToastService } from '../../shared/services/toast.service';
import {
  AccessRight,
  LibraryBookDetailDto,
  LibraryBorrowerType,
  LibraryCirculationEntryDto,
  LibraryClient,
  LibraryCopyDto,
  LibraryCopyStatus,
  RemoveLibraryCopyCommand,
} from '../../web-api-client';
import { borrowerTypeLabel, calendarDateText, copyStatusLabel, moneyText } from './library.logic';

/** The text shown in the history for a loan that is still open. */
const openLoanLabel = $localize`:@@library.openLoan:On loan`;

/** One title of the catalogue (EDP-67): its copies with their holders, its circulation history, and removing a mistake. */
@Component({
  selector: 'app-library-title-detail',
  imports: [MatButtonModule, DataTableComponent, EmptyStateComponent, HasRightDirective],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './library-title-detail.component.html',
  styleUrl: './library.page.css',
})
export class LibraryTitleDetailComponent {
  private readonly library = inject(LibraryClient);
  private readonly toast = inject(ToastService);
  private readonly confirmation = inject(ConfirmationService);

  readonly campusId = input.required<string>();
  readonly bookId = input.required<string>();
  /** The catalogue as last loaded: the title is read again whenever it changes. */
  readonly catalog = input.required<unknown>();
  readonly closed = output<void>();
  /** A copy or the title was removed: whoever lists the catalogue must read it again. */
  readonly changed = output<void>();
  /** The barcode of a copy on the shelf that is lost or damaged. */
  readonly writeOff = output<string>();

  protected readonly moduleLibrary = MODULE_CODES.library;
  protected readonly rightDelete = AccessRight.Delete;
  protected readonly rightApprove = AccessRight.Approve;
  protected readonly onShelf = LibraryCopyStatus.Available;

  protected readonly bookDetail = signal<LibraryBookDetailDto | null>(null);
  protected readonly detailError = signal<string | null>(null);
  protected readonly moneyText = moneyText;

  constructor() {
    effect(() => {
      const id = this.bookId();
      this.catalog();
      untracked(() => this.loadBook(id));
    });
  }

  /** The buttons of each copy row, from the template. */
  private readonly copyActionsCell = viewChild<TemplateRef<DataTableCellContext<LibraryCopyDto>>>('copyActionsCell');

  readonly copyColumns = computed<DataTableColumn<LibraryCopyDto>[]>(() => [
    { key: 'barcode', header: $localize`:@@library.column.barcode:Barcode`, valueFn: (c) => c.barcode },
    { key: 'status', filter: true, header: $localize`:@@library.column.copyStatus:Status`, valueFn: (c) => copyStatusLabel(c.status) },
    { key: 'holder', header: $localize`:@@library.column.holder:Current holder`, valueFn: (c) => (c.holderName ? `${c.holderName} (${borrowerTypeLabel(c.holderType ?? LibraryBorrowerType.Student)})` : null) },
    { key: 'due', header: $localize`:@@library.column.due:Due`, valueFn: (c) => calendarDateText(c.dueDate) },
    { key: 'writeOff', header: $localize`:@@library.column.writeOffReason:Write-off reason`, valueFn: (c) => c.writeOffReason ?? null },
    { key: 'actions', header: $localize`:@@library.column.action:Action`, sortable: false, cell: this.copyActionsCell() },
  ]);

  readonly historyColumns: DataTableColumn<LibraryCirculationEntryDto>[] = [
    { key: 'barcode', header: $localize`:@@library.column.barcode:Barcode`, valueFn: (h) => h.barcode },
    { key: 'borrower', header: $localize`:@@library.column.borrower:Borrower`, valueFn: (h) => `${h.borrowerName} (${borrowerTypeLabel(h.borrowerType)})` },
    { key: 'issued', header: $localize`:@@library.column.issued:Issued`, valueFn: (h) => calendarDateText(h.issueDate) },
    { key: 'historyDue', header: $localize`:@@library.column.due:Due`, valueFn: (h) => calendarDateText(h.dueDate) },
    { key: 'returned', header: $localize`:@@library.column.returned:Returned`, valueFn: (h) => calendarDateText(h.returnDate) ?? openLoanLabel },
    { key: 'historyFine', header: $localize`:@@library.column.fine:Fine so far`, valueFn: (h) => moneyText(h.fineAmount, this.bookDetail()), align: 'right' },
  ];

  /** Removes a copy entered by mistake, after a confirmation. The server keeps a copy that was ever lent. */
  removeCopy(copy: LibraryCopyDto): void {
    const campus = this.campusId();
    this.confirmRemoval(copy.barcode, $localize`:@@library.removeCopyMessage:The copy is removed from the catalogue. A copy that was ever lent is kept.`, () =>
      this.library.removeCopy(new RemoveLibraryCopyCommand({ campusId: campus, barcode: copy.barcode })).subscribe({
        next: () => {
          this.toast.success($localize`:@@library.copyRemoved:The copy is removed.`);
          this.changed.emit();
        },
        error: (error: unknown) => this.toast.error(error),
      }),
    );
  }

  /** Removes the open title and its copies, after a confirmation. The server keeps a title that was ever lent. */
  removeBook(book: { readonly id: string; readonly title: string }): void {
    this.confirmRemoval(book.title, $localize`:@@library.removeBookMessage:The title and its copies are removed from the catalogue. A title that was ever lent is kept.`, () =>
      this.library.removeBook(book.id).subscribe({
        next: () => {
          this.toast.success($localize`:@@library.bookRemoved:The title is removed.`);
          this.closed.emit();
          this.changed.emit();
        },
        error: (error: unknown) => this.toast.error(error),
      }),
    );
  }

  private confirmRemoval(item: string, message: string, remove: () => void): void {
    const data: ConfirmDialogData = {
      kind: 'delete',
      title: $localize`:@@library.removeTitle:Remove from the catalogue?`,
      item,
      message,
      confirmLabel: $localize`:@@library.removeConfirm:Remove`,
    };
    this.confirmation.ask(data).pipe(filter((confirmed) => confirmed === true))
      .subscribe(() => remove());
  }

  private loadBook(id: string): void {
    this.detailError.set(null);
    this.library.getBook(id).subscribe({
      next: (detail) => this.bookDetail.set(detail),
      error: (error: unknown) => this.detailError.set(String(error)),
    });
  }
}
