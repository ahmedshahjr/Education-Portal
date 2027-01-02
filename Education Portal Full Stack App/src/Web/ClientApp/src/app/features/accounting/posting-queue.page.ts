import { ChangeDetectionStrategy, Component, computed, inject, signal, TemplateRef, viewChild } from '@angular/core';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { RouterLink } from '@angular/router';
import { LocalDatePipe } from '../../core/i18n/local-date.pipe';
import { problemMessages } from '../../core/http/problem-details';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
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
import { FilterBarComponent } from '../../shared/components/filter-bar/filter-bar.component';

/**
 * The sub-ledger posting queue (EDP-46): the fee postings to the general ledger with their status, retry count and linked voucher,
 * filtered by campus, status and queued date, with a retry of the failed ones. The server checks the rights on every request, so
 * the retry button is shown to everyone who can open the screen.
 */
@Component({
  selector: 'app-posting-queue-page',
  imports: [
    DataTableComponent,
    LocalDatePipe,
    MatButtonModule,
    MatCardModule,
    MatDatepickerModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    RouterLink,
    FilterBarComponent,],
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

  private readonly queuedAtCell = viewChild.required<TemplateRef<DataTableCellContext<PostingQueueItemDto>>>('queuedAtCell');
  private readonly voucherCell = viewChild.required<TemplateRef<DataTableCellContext<PostingQueueItemDto>>>('voucherCell');
  private readonly actionsCell = viewChild.required<TemplateRef<DataTableCellContext<PostingQueueItemDto>>>('actionsCell');

  protected readonly columns = computed<DataTableColumn<PostingQueueItemDto>[]>(() => [
    { key: 'eventId', header: $localize`:@@postingQueue.col.eventId:Entry reference`, valueFn: (r) => r.id.slice(0, 8) },
    { key: 'campus', header: $localize`:@@postingQueue.col.campus:Campus`, valueFn: (r) => this.campusName(r.campusId) },
    { key: 'source', header: $localize`:@@postingQueue.col.source:Source`, valueFn: (r) => r.source },
    { key: 'eventType', filter: true, header: $localize`:@@postingQueue.col.eventType:Event type`, valueFn: (r) => r.eventType },
    { key: 'queuedAt', header: $localize`:@@postingQueue.col.queuedAt:Queued at`, valueFn: (r) => r.createdAt.toISOString(), cell: this.queuedAtCell() },
    { key: 'status', header: $localize`:@@postingQueue.col.status:Status`, valueFn: (r) => r.status },
    { key: 'attempts', header: $localize`:@@postingQueue.col.attempts:Retries`, valueFn: (r) => r.attempts },
    { key: 'voucher', header: $localize`:@@postingQueue.col.voucher:Voucher`, valueFn: (r) => r.voucherNumber ?? '', cell: this.voucherCell() },
    { key: 'actions', header: $localize`:@@postingQueue.col.actions:Actions`, sortable: false, stickyEnd: true, cell: this.actionsCell() },
  ]);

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
