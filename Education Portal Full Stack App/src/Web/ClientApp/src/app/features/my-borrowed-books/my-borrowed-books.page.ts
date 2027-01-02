import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { problemMessages } from '../../core/http/problem-details';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { LibraryClient, MyLibraryLoanDto } from '../../web-api-client';

/** The signed-in person's own library loans, read only (EDP-67). The server only ever returns their own. */
@Component({
  selector: 'app-my-borrowed-books-page',
  imports: [CalendarDatePipe, MatCardModule, EmptyStateComponent, LoadingStateComponent, PageHeaderComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './my-borrowed-books.page.html',
  styleUrl: './my-borrowed-books.page.css',
})
export class MyBorrowedBooksPage {
  private readonly library = inject(LibraryClient);

  protected readonly loans = signal<readonly MyLibraryLoanDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loadError.set(null);
    this.loans.set(null);
    this.library.getMyLoans().subscribe({
      next: (loans) => this.loans.set(loans),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }
}
