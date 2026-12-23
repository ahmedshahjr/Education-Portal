import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal, TemplateRef, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { LocalDatePipe } from '../../core/i18n/local-date.pipe';
import { problemMessages } from '../../core/http/problem-details';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { ToastService } from '../../shared/services/toast.service';
import { catchError, of, startWith, switchMap } from 'rxjs';
import { audienceLabel, EVENT_AUDIENCES } from '../school-events/school-events.logic';
import { BroadcastsClient, DeliveryLogDto, DeliveryLogsClient, EventAudience, OutboxChannel, OutboxStatus, SendBroadcastCommand } from '../../web-api-client';
import {
  BROADCAST_BODY_MAX_LENGTH,
  BROADCAST_TITLE_MAX_LENGTH,
  DELIVERY_STATUSES,
  deliveryChannelLabel,
  deliveryStatusLabel,
} from './communication.logic';

/** A delivery log row as the table shows it. */
interface DeliveryRow {
  readonly id: string;
  readonly subject: string;
  readonly channel: string;
  readonly status: OutboxStatus;
  readonly statusLabel: string;
  readonly attempts: number;
  readonly created: string;
  readonly sent: string;
}

/**
 * Broadcasts to a school audience by email, and the delivery log of what was sent, what is being retried and what failed. A
 * failed message can be retried by hand. Needs the Parent communication module and rights (AGENTS.md section 2).
 */
@Component({
  selector: 'app-communication-page',
  imports: [ReactiveFormsModule, MatButtonModule, MatCardModule, MatFormFieldModule, MatInputModule, MatSelectModule, DataTableComponent, PageHeaderComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './communication.page.html',
  styleUrl: '../academics/academics.css',
})
export class CommunicationPage implements OnInit {
  private readonly broadcasts = inject(BroadcastsClient);
  private readonly deliveryLogs = inject(DeliveryLogsClient);
  private readonly toast = inject(ToastService);
  private readonly dates = new LocalDatePipe();
  private readonly statusCell = viewChild.required<TemplateRef<DataTableCellContext<DeliveryRow>>>('statusCell');
  private readonly retryCell = viewChild.required<TemplateRef<DataTableCellContext<DeliveryRow>>>('retryCell');

  protected readonly audiences = EVENT_AUDIENCES;
  protected readonly audienceLabel = audienceLabel;
  protected readonly statuses = DELIVERY_STATUSES;
  protected readonly statusLabel = deliveryStatusLabel;
  protected readonly failedStatus = OutboxStatus.DeadLetter;
  protected readonly titleMax = BROADCAST_TITLE_MAX_LENGTH;
  protected readonly bodyMax = BROADCAST_BODY_MAX_LENGTH;

  protected readonly logs = signal<readonly DeliveryLogDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly statusFilter = signal<OutboxStatus | undefined>(undefined);
  protected readonly sending = signal(false);
  protected readonly retryingId = signal<string | null>(null);
  protected readonly errors = signal<readonly string[]>([]);
  /** How many accounts the chosen audience reaches; null while counting or when the count failed. */
  protected readonly recipients = signal<number | null>(null);

  readonly form = inject(FormBuilder).nonNullable.group({
    title: ['', [Validators.required, Validators.maxLength(BROADCAST_TITLE_MAX_LENGTH)]],
    body: ['', Validators.maxLength(BROADCAST_BODY_MAX_LENGTH)],
    audience: [EventAudience.All as EventAudience, Validators.required],
  });

  protected readonly rows = computed<readonly DeliveryRow[]>(() =>
    (this.logs() ?? []).map((log) => ({
      id: log.id,
      subject: log.subject,
      channel: deliveryChannelLabel(log.deliveredVia ?? log.channel),
      status: log.status,
      statusLabel: deliveryStatusLabel(log.status),
      attempts: log.attempts,
      created: this.dates.transform(log.created, 'dateTime'),
      sent: log.sentAt ? this.dates.transform(log.sentAt, 'dateTime') : '',
    }))
  );

  protected readonly columns = computed<DataTableColumn<DeliveryRow>[]>(() => [
    { key: 'subject', header: $localize`:@@communication.colSubject:Message`, valueFn: (r) => r.subject },
    { key: 'channel', header: $localize`:@@communication.colChannel:Channel`, valueFn: (r) => r.channel },
    { key: 'status', header: $localize`:@@communication.colStatus:Status`, valueFn: (r) => r.statusLabel, cell: this.statusCell() },
    { key: 'attempts', header: $localize`:@@communication.colAttempts:Attempts`, align: 'right', valueFn: (r) => r.attempts },
    { key: 'created', header: $localize`:@@communication.colCreated:Queued at`, valueFn: (r) => r.created },
    { key: 'sent', header: $localize`:@@communication.colSent:Sent at`, valueFn: (r) => r.sent },
    { key: 'actions', header: $localize`:@@common.actions:Actions`, sortable: false, align: 'right', cell: this.retryCell() },
  ]);

  constructor() {
    // The preview is recounted for every audience chosen. A slower earlier reply is dropped (switchMap).
    this.form.controls.audience.valueChanges
      .pipe(
        startWith(this.form.controls.audience.value),
        switchMap((audience) => this.broadcasts.recipientCount(audience).pipe(catchError(() => of(null)))),
        takeUntilDestroyed(),
      )
      .subscribe((count) => this.recipients.set(count));
  }

  ngOnInit(): void {
    this.load();
  }

  protected load(): void {
    this.loadError.set(null);
    this.logs.set(null);
    this.deliveryLogs.getDeliveryLogs(this.statusFilter()).subscribe({
      next: (logs) => this.logs.set(logs),
      error: (error: unknown) => {
        this.logs.set([]);
        this.loadError.set(problemMessages(error)[0]);
      },
    });
  }

  protected changeFilter(status: OutboxStatus | undefined): void {
    this.statusFilter.set(status);
    this.load();
  }

  protected send(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    this.sending.set(true);
    this.errors.set([]);
    this.broadcasts
      .sendBroadcast(
        new SendBroadcastCommand({
          title: value.title.trim(),
          body: value.body.trim() || undefined,
          audience: value.audience,
        })
      )
      .subscribe({
        next: (queued) => {
          this.sending.set(false);
          this.form.reset({ title: '', body: '', audience: EventAudience.All });
          this.toast.success($localize`:@@communication.sent:Queued for ${queued}:count: people.`);
          this.load();
        },
        error: (error: unknown) => {
          this.sending.set(false);
          this.errors.set(problemMessages(error));
        },
      });
  }

  protected retry(row: DeliveryRow): void {
    this.retryingId.set(row.id);
    this.deliveryLogs.retryDelivery(row.id).subscribe({
      next: () => {
        this.retryingId.set(null);
        this.toast.success($localize`:@@communication.retried:The message is queued again.`);
        this.load();
      },
      error: (error: unknown) => {
        this.retryingId.set(null);
        this.toast.error(problemMessages(error)[0]);
      },
    });
  }
}
