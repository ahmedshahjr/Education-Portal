import { ChangeDetectionStrategy, Component, computed, input, output, TemplateRef, viewChild } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MODULE_CODES } from '../../core/modules/modules.service';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { HasRightDirective } from '../../shared/directives/has-right.directive';
import { AccessRight, LibraryCatalogDto, LibraryLoanDto, LibraryLoanStatus } from '../../web-api-client';
import { borrowerTypeLabel, calendarDateText, loanStatusLabel, moneyText } from './library.logic';

/** The open loans of a campus with their overdue days and the fine so far (EDP-67). */
@Component({
  selector: 'app-library-loans-list',
  imports: [MatButtonModule, DataTableComponent, HasRightDirective],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './library-loans-list.component.html',
  styleUrl: './library.page.css',
})
export class LibraryLoansListComponent {
  /** The catalogue of the campus, or null while it loads. */
  readonly catalog = input.required<LibraryCatalogDto | null>();
  /** The barcode of a loan whose copy is back, or lost by its borrower. */
  readonly returned = output<string>();
  readonly lost = output<string>();
  protected readonly moduleLibrary = MODULE_CODES.library;
  protected readonly rightEdit = AccessRight.Edit;
  protected readonly rightApprove = AccessRight.Approve;
  protected readonly loanStatusLabel = loanStatusLabel;
  protected readonly overdueStatus = LibraryLoanStatus.Overdue;

  /** The status badge of an open loan. Its template is read after the view is created, so the loan columns are computed. */
  private readonly loanStatusCell = viewChild.required<TemplateRef<DataTableCellContext<LibraryLoanDto>>>('loanStatusCell');
  private readonly loanActionsCell = viewChild.required<TemplateRef<DataTableCellContext<LibraryLoanDto>>>('loanActionsCell');

  readonly loanColumns = computed<DataTableColumn<LibraryLoanDto>[]>(() => [
    { key: 'barcode', header: $localize`:@@library.column.barcode:Barcode`, valueFn: (l) => l.barcode },
    { key: 'title', header: $localize`:@@library.column.loanTitle:Title`, valueFn: (l) => l.title },
    { key: 'borrower', header: $localize`:@@library.column.borrower:Borrower`, valueFn: (l) => `${l.borrowerName} (${borrowerTypeLabel(l.borrowerType)})` },
    { key: 'issued', header: $localize`:@@library.column.issued:Issued`, valueFn: (l) => calendarDateText(l.issueDate) },
    { key: 'due', header: $localize`:@@library.column.due:Due`, valueFn: (l) => calendarDateText(l.dueDate) },
    { key: 'overdue', header: $localize`:@@library.column.overdue:Overdue days`, valueFn: (l) => l.overdueDays, align: 'right' },
    { key: 'fine', header: $localize`:@@library.column.fine:Fine so far`, valueFn: (l) => moneyText(l.accruedFine, this.catalog()), align: 'right' },
    { key: 'status', filter: true, header: $localize`:@@library.column.loanStatus:Status`, valueFn: (l) => loanStatusLabel(l.status), cell: this.loanStatusCell() },
    { key: 'actions', header: $localize`:@@common.actions:Actions`, sortable: false, stickyEnd: true, cell: this.loanActionsCell() },
  ]);
}
