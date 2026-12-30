import { ChangeDetectionStrategy, Component, computed, input, TemplateRef, viewChild } from '@angular/core';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { LibraryCatalogDto, LibraryLoanDto, LibraryLoanStatus } from '../../web-api-client';
import { borrowerTypeLabel, calendarDateText, loanStatusLabel, moneyText } from './library.logic';

/** The open loans of a campus with their overdue days and the fine so far (EDP-67). */
@Component({
  selector: 'app-library-loans-list',
  imports: [DataTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './library-loans-list.component.html',
  styleUrl: './library.page.css',
})
export class LibraryLoansListComponent {
  /** The catalogue of the campus, or null while it loads. */
  readonly catalog = input.required<LibraryCatalogDto | null>();
  protected readonly loanStatusLabel = loanStatusLabel;
  protected readonly overdueStatus = LibraryLoanStatus.Overdue;

  /** The status badge of an open loan. Its template is read after the view is created, so the loan columns are computed. */
  private readonly loanStatusCell = viewChild.required<TemplateRef<DataTableCellContext<LibraryLoanDto>>>('loanStatusCell');

  readonly loanColumns = computed<DataTableColumn<LibraryLoanDto>[]>(() => [
    { key: 'barcode', header: $localize`:@@library.column.barcode:Barcode`, valueFn: (l) => l.barcode },
    { key: 'title', header: $localize`:@@library.column.loanTitle:Title`, valueFn: (l) => l.title },
    { key: 'borrower', header: $localize`:@@library.column.borrower:Borrower`, valueFn: (l) => `${l.borrowerName} (${borrowerTypeLabel(l.borrowerType)})` },
    { key: 'issued', header: $localize`:@@library.column.issued:Issued`, valueFn: (l) => calendarDateText(l.issueDate) },
    { key: 'due', header: $localize`:@@library.column.due:Due`, valueFn: (l) => calendarDateText(l.dueDate) },
    { key: 'overdue', header: $localize`:@@library.column.overdue:Overdue days`, valueFn: (l) => l.overdueDays, align: 'right' },
    { key: 'fine', header: $localize`:@@library.column.fine:Fine so far`, valueFn: (l) => moneyText(l.accruedFine, this.catalog()), align: 'right' },
    { key: 'status', filter: true, header: $localize`:@@library.column.loanStatus:Status`, valueFn: (l) => loanStatusLabel(l.status), cell: this.loanStatusCell() },
  ]);
}
