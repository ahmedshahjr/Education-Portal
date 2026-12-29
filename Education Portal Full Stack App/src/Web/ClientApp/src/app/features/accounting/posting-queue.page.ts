import {
  ChangeDetectionStrategy,
  Component,
  inject,
  signal,
} from '@angular/core';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { RouterLink } from '@angular/router';
import { LocalDatePipe } from '../../core/i18n/local-date.pipe';
import { problemMessages } from '../../core/http/problem-details';
import { fromPickerDate, toPickerDate } from '../../shared/date/picker-date';
import { ToastService } from '../../shared/services/toast.service';
import {
  CampusDto,
  CampusesClient,
  FeePostingStatus,
  JournalSource,
  PostingQueueClient,
  PostingQueueItemDto,
  RetryFailedPostingsResult,
} from '../../web-api-client';
import { utcDateOrUndefined } from './posting-queue.logic';

/**
 * The sub-ledger posting queue (EDP-46): the fee postings to the general ledger with their status, retry count and linked voucher,
 * filtered by campus, status and queued date, with a retry of the failed ones. The server checks the rights on every request, so
 * the retry button is shown to everyone who can open the screen.
 */
@Component({
  selector: 'app-posting-queue-page',
  imports: [
    MatTableModule,
    LocalDatePipe,
    MatButtonModule,
    MatCardModule,
    MatDatepickerModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    RouterLink,
  ],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './posting-queue.page.html',
  styleUrl: './posting-queue.page.css',
})
export class PostingQueuePage {
  private readonly queue = inject(PostingQueueClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly toast = inject(ToastService);

  protected readonly postings = signal<PostingQueueItemDto[]>([]);
  protected readonly campuses = signal<CampusDto[]>([]);
  protected readonly errors = signal<string[]>([]);
  protected readonly message = signal('');
  protected readonly retrying = signal(false);
  protected readonly selected = signal<PostingQueueItemDto | null>(null);

  protected readonly statuses = Object.values(FeePostingStatus);
  protected readonly feesSource = JournalSource.Fees;
  protected readonly sourceFilter = signal<JournalSource | null>(null);
  protected readonly statusFilter = signal<FeePostingStatus | null>(null);
  protected readonly campusFilter = signal<string | null>(null);
  protected readonly fromDate = signal('');
  protected readonly toDate = signal('');
  protected readonly toPickerDate = toPickerDate;
  protected readonly fromPickerDate = fromPickerDate;

  constructor() {
    this.campusesClient.getCampuses().subscribe({
      next: (campuses) => this.campuses.set(campuses),
      error: (error: unknown) => this.errors.set(problemMessages(error)),
    });
    this.load();
  }

  protected campusName(campusId: string): string {
    return this.campuses().find((c) => c.id === campusId)?.name ?? campusId;
  }

  /** Reloads the queue with the current filters. */
  protected load(): void {
    this.errors.set([]);
    this.queue
      .getQueue(
        undefined,
        this.campusFilter() ?? undefined,
        this.statusFilter() ?? undefined,
        utcDateOrUndefined(this.fromDate()),
        utcDateOrUndefined(this.toDate()),
        this.sourceFilter() ?? undefined,
      )
      .subscribe({
        next: (postings) => this.postings.set(postings),
        error: (error: unknown) => this.errors.set(problemMessages(error)),
      });
  }

  protected open(posting: PostingQueueItemDto): void {
    this.selected.set(posting);
  }

  protected closeDetails(): void {
    this.selected.set(null);
  }

  /** Posts the failed postings again now, then reloads the queue. */
  protected retryFailed(): void {
    this.errors.set([]);
    this.message.set('');
    this.retrying.set(true);
    this.queue.retryFailed(undefined).subscribe({
      next: (result: RetryFailedPostingsResult) => {
        this.retrying.set(false);
        this.message.set(
          $localize`:@@postingQueue.retryResult:Posted ${result.posted}:posted: and failed ${result.failed}:failed:.`,
        );
        this.toast.success(this.message());
        this.load();
      },
      error: (error: unknown) => {
        this.retrying.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
