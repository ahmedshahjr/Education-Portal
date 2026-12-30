import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal, TemplateRef, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { LocalDatePipe } from '../../core/i18n/local-date.pipe';
import { problemMessages } from '../../core/http/problem-details';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { ToastService } from '../../shared/services/toast.service';
import { StatusBadgeComponent } from '../../shared/components/status-badge/status-badge.component';
import { catchError, map, of, startWith, switchMap } from 'rxjs';
import { classLevelLabel } from '../school-page/school-page.labels';
import { audienceLabel, EVENT_AUDIENCES } from '../school-events/school-events.logic';
import { dateKey } from '../academic-calendar/academic-calendar.logic';
import { DeliveryLogApi } from './delivery-log.api';
import {
  BroadcastDto,
  BroadcastsClient,
  CampusDto,
  CampusesClient,
  ClassLevel,
  DeliveryLogDto,
  DeliveryLogsClient,
  Grade,
  EventAudience,
  OutboxChannel,
  OutboxStatus,
  SchoolRoleDto,
  SchoolRolesClient,
  SectionListItemDto,
  SectionsClient,
  SendBroadcastCommand,
} from '../../web-api-client';
import {
  BROADCAST_BODY_MAX_LENGTH,
  BROADCAST_TITLE_MAX_LENGTH,
  audienceName,
  broadcastSummary,
  DELIVERY_CHANNELS,
  DELIVERY_STATUSES,
  deliveryChannelLabel,
  deliveryRangeMessage,
  deliveryStatusLabel,
  deliveryStatusTone,
  DeliveryTimelineStep,
  deliveryTimeline,
  isValidDeliveryRange,
} from './communication.logic';

/** A delivery log row as the table shows it. `log` is the API's row, for the detail view's timeline. */
interface DeliveryRow {
  readonly id: string;
  readonly log: DeliveryLogDto;
  readonly subject: string;
  readonly campus: string;
  readonly channel: string;
  readonly deliveredVia: string;
  readonly status: OutboxStatus;
  readonly statusLabel: string;
  readonly attempts: number;
  readonly created: string;
  readonly sent: string;
}

/** A past broadcast as the list shows it. */
interface BroadcastRow {
  readonly id: string;
  readonly title: string;
  readonly audience: string;
  readonly channels: string;
  readonly recipients: number;
  readonly sentBy: string;
  readonly sentAt: string;
  readonly summary: string;
}

/**
 * Broadcasts to a school audience by email, the list of past broadcasts, and the delivery log of what was sent, what is being
 * retried and what failed. A failed message can be retried by hand. Needs the Parent communication module and rights (AGENTS.md section 2).
 */
@Component({
  selector: 'app-communication-page',
  imports: [ReactiveFormsModule, MatButtonModule, MatCardModule, MatDatepickerModule, MatFormFieldModule, MatInputModule, MatSelectModule, DataTableComponent, PageHeaderComponent, StatusBadgeComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  providers: [provideNativeDateAdapter()],
  templateUrl: './communication.page.html',
  styleUrl: '../academics/academics.css',
})
export class CommunicationPage implements OnInit {
  private readonly broadcasts = inject(BroadcastsClient);
  private readonly deliveryLogs = inject(DeliveryLogsClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly rolesClient = inject(SchoolRolesClient);
  private readonly sectionsClient = inject(SectionsClient);
  private readonly toast = inject(ToastService);
  private readonly dates = new LocalDatePipe();
  private readonly deliveryLogApi = inject(DeliveryLogApi);
  private readonly statusCell = viewChild.required<TemplateRef<DataTableCellContext<DeliveryRow>>>('statusCell');
  private readonly retryCell = viewChild.required<TemplateRef<DataTableCellContext<DeliveryRow>>>('retryCell');

  protected readonly audiences = EVENT_AUDIENCES;
  protected readonly audienceLabel = audienceLabel;
  protected readonly statuses = DELIVERY_STATUSES;
  protected readonly statusLabel = deliveryStatusLabel;
  protected readonly channels = DELIVERY_CHANNELS;
  protected readonly channelLabel = deliveryChannelLabel;
  protected readonly failedStatus = OutboxStatus.DeadLetter;
  protected readonly statusTone = deliveryStatusTone;
  protected readonly titleMax = BROADCAST_TITLE_MAX_LENGTH;
  protected readonly bodyMax = BROADCAST_BODY_MAX_LENGTH;

  protected readonly logs = signal<readonly DeliveryLogDto[] | null>(null);
  /** The delivery row whose detail is open, by its id; null when none is chosen. */
  protected readonly selectedId = signal<string | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly pastBroadcasts = signal<readonly BroadcastDto[] | null>(null);
  protected readonly broadcastsError = signal<string | null>(null);
  protected readonly statusFilter = signal<OutboxStatus | undefined>(undefined);
  protected readonly channelFilter = signal<OutboxChannel | undefined>(undefined);
  protected readonly campuses = signal<readonly CampusDto[]>([]);
  protected readonly campusFilter = signal<string | undefined>(undefined);
  protected readonly classLevels = Object.values(ClassLevel);
  protected readonly classLevelName = classLevelLabel;
  protected readonly roles = signal<readonly SchoolRoleDto[]>([]);
  protected readonly sections = signal<readonly SectionListItemDto[]>([]);
  protected readonly fromFilter = signal<Date | null>(null);
  protected readonly toFilter = signal<Date | null>(null);
  protected readonly rangeError = computed(() => {
    const from = this.fromFilter();
    const to = this.toFilter();
    const valid = isValidDeliveryRange(from ? dateKey(from) : null, to ? dateKey(to) : null);
    return valid ? null : deliveryRangeMessage();
  });
  protected readonly sending = signal(false);
  protected readonly retryingId = signal<string | null>(null);
  protected readonly errors = signal<readonly string[]>([]);
  /** How many accounts the chosen audience reaches; null while counting or when the count failed. */
  protected readonly recipients = signal<number | null>(null);

  readonly form = inject(FormBuilder).nonNullable.group({
    title: ['', [Validators.required, Validators.maxLength(BROADCAST_TITLE_MAX_LENGTH)]],
    body: ['', Validators.maxLength(BROADCAST_BODY_MAX_LENGTH)],
    audience: [EventAudience.All as EventAudience, Validators.required],
    campusId: [''],
    grade: [null as ClassLevel | null],
    roleId: [''],
    sectionId: [''],
  });

  protected readonly rows = computed<readonly DeliveryRow[]>(() =>
    (this.logs() ?? []).map((log) => ({
      id: log.id,
      log,
      subject: log.subject,
      campus: this.campusCell(log),
      channel: deliveryChannelLabel(log.channel),
      deliveredVia: log.deliveredVia ? deliveryChannelLabel(log.deliveredVia) : $localize`:@@communication.notDelivered:Not sent yet`,
      status: log.status,
      statusLabel: deliveryStatusLabel(log.status),
      attempts: log.attempts,
      created: this.dates.transform(log.created, 'dateTime'),
      sent: log.sentAt ? this.dates.transform(log.sentAt, 'dateTime') : '',
    }))
  );

  /** The open delivery row, read from the current rows so a reload (after a retry) shows its new state. */
  protected readonly selectedRow = computed<DeliveryRow | null>(() => this.rows().find((row) => row.id === this.selectedId()) ?? null);

  /** The open delivery's timeline: no body, no recipient, only times, statuses and the short error code. */
  protected readonly timeline = computed<readonly DeliveryTimelineStep[]>(() => {
    const row = this.selectedRow();
    if (row === null) {
      return [];
    }
    return deliveryTimeline(row.log, {
      queued: $localize`:@@communication.timelineQueued:Queued`,
      nextAttempt: $localize`:@@communication.timelineNextAttempt:Next attempt due`,
      sent: $localize`:@@communication.timelineSent:Sent`,
      deadLetter: $localize`:@@communication.timelineDeadLetter:Dead letter`,
      channelLabel: deliveryChannelLabel,
      format: (value: Date) => this.dates.transform(value, 'dateTime'),
    });
  });

  protected readonly broadcastRows = computed<readonly BroadcastRow[]>(() =>
    (this.pastBroadcasts() ?? []).map((broadcast) => {
      const audience = audienceName(broadcast.targetAudience);
      return {
        id: broadcast.id,
        title: broadcast.title,
        audience: audience ? audienceLabel(audience) : $localize`:@@communication.notRecorded:Not recorded`,
        channels: broadcast.channels.map((channel) => deliveryChannelLabel(channel)).join(', '),
        recipients: broadcast.recipients,
        sentBy: broadcast.sentBy ?? $localize`:@@communication.notRecorded:Not recorded`,
        sentAt: this.dates.transform(broadcast.sentAt, 'dateTime'),
        summary: broadcastSummary(broadcast.delivery.sent, broadcast.delivery.pending, broadcast.delivery.failed),
      };
    })
  );

  protected readonly columns = computed<DataTableColumn<DeliveryRow>[]>(() => [
    { key: 'created', header: $localize`:@@communication.colCreated:Queued at`, valueFn: (r) => r.created },
    { key: 'campus', header: $localize`:@@communication.colCampus:Campus`, valueFn: (r) => r.campus },
    { key: 'subject', header: $localize`:@@communication.colSubject:Message`, valueFn: (r) => r.subject },
    { key: 'channel', header: $localize`:@@communication.colChannel:Channel`, valueFn: (r) => r.channel },
    { key: 'deliveredVia', filter: true, header: $localize`:@@communication.colDeliveredVia:Delivered via`, valueFn: (r) => r.deliveredVia },
    { key: 'status', header: $localize`:@@communication.colStatus:Status`, valueFn: (r) => r.statusLabel, cell: this.statusCell() },
    { key: 'attempts', header: $localize`:@@communication.colAttempts:Attempts`, align: 'right', valueFn: (r) => r.attempts },
    { key: 'sent', header: $localize`:@@communication.colSent:Sent at`, valueFn: (r) => r.sent },
    { key: 'actions', header: $localize`:@@common.actions:Actions`, sortable: false, align: 'right', cell: this.retryCell() },
  ]);

  protected readonly broadcastColumns = computed<DataTableColumn<BroadcastRow>[]>(() => [
    { key: 'title', header: $localize`:@@communication.colBroadcastTitle:Title`, valueFn: (r) => r.title },
    { key: 'audience', filter: true, header: $localize`:@@communication.colAudience:For`, valueFn: (r) => r.audience },
    { key: 'channels', filter: true, header: $localize`:@@communication.colBroadcastChannels:Channels`, valueFn: (r) => r.channels },
    { key: 'recipients', header: $localize`:@@communication.colRecipients:Recipients`, align: 'right', valueFn: (r) => r.recipients },
    { key: 'sentBy', header: $localize`:@@communication.colSentBy:Sent by`, valueFn: (r) => r.sentBy },
    { key: 'sentAt', header: $localize`:@@communication.colBroadcastSent:Sent at`, valueFn: (r) => r.sentAt },
    { key: 'summary', header: $localize`:@@communication.colDelivery:Delivery`, valueFn: (r) => r.summary },
  ]);

  constructor() {
    // The preview is recounted for every audience and narrowing chosen. A slower earlier reply is dropped (switchMap).
    this.form.valueChanges
      .pipe(
        startWith(this.form.getRawValue()),
        map(() => this.form.getRawValue()),
        switchMap((value) =>
          this.broadcasts
            .recipientCount(value.audience, value.campusId || undefined, value.grade, value.sectionId || undefined, value.roleId || undefined)
            .pipe(catchError(() => of(null)))
        ),
        takeUntilDestroyed(),
      )
      .subscribe((count) => this.recipients.set(count));
  }

  ngOnInit(): void {
    this.campusesClient.getCampuses().subscribe({ next: (campuses) => this.campuses.set(campuses), error: () => this.campuses.set([]) });
    this.rolesClient.getRoles().subscribe({ next: (roles) => this.roles.set(roles), error: () => this.roles.set([]) });
    this.sectionsClient.getSections().subscribe({ next: (sections) => this.sections.set(sections), error: () => this.sections.set([]) });
    this.load();
  }

  protected load(): void {
    this.loadBroadcasts();
    this.loadLog();
  }

  private loadBroadcasts(): void {
    this.broadcastsError.set(null);
    this.pastBroadcasts.set(null);
    this.broadcasts.getBroadcasts().subscribe({
      next: (list) => this.pastBroadcasts.set(list),
      error: (error: unknown) => {
        this.pastBroadcasts.set([]);
        this.broadcastsError.set(problemMessages(error)[0]);
      },
    });
  }

  private loadLog(): void {
    // A range that the API would refuse is not sent; the message above the table says why.
    if (this.rangeError() !== null) {
      return;
    }

    this.loadError.set(null);
    this.logs.set(null);
    const from = this.fromFilter();
    const to = this.toFilter();
    this.deliveryLogApi
      .read({ status: this.statusFilter(), channel: this.channelFilter(), from, to, campusId: this.campusFilter() })
      .subscribe({
      next: (logs) => this.logs.set(logs),
      error: (error: unknown) => {
        this.logs.set([]);
        this.loadError.set(problemMessages(error)[0]);
      },
    });
  }

  protected changeFilter(status: OutboxStatus | undefined): void {
    this.statusFilter.set(status);
    this.loadLog();
  }

  changeChannel(channel: OutboxChannel | undefined): void {
    this.channelFilter.set(channel);
    this.loadLog();
  }

  changeCampus(campusId: string | undefined): void {
    this.campusFilter.set(campusId);
    this.loadLog();
  }

  changeFrom(day: Date | null): void {
    this.fromFilter.set(day);
    this.loadLog();
  }

  changeTo(day: Date | null): void {
    this.toFilter.set(day);
    this.loadLog();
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
          campusId: value.campusId || undefined,
          // NSwag types this property as the unrelated Grade class (a name clash); the value is a ClassLevel.
          grade: (value.grade ?? undefined) as unknown as Grade | undefined,
          roleId: value.roleId || undefined,
          sectionId: value.sectionId || undefined,
        })
      )
      .subscribe({
        next: (queued) => {
          this.sending.set(false);
          this.form.reset({ title: '', body: '', audience: EventAudience.All, campusId: '', grade: null, sectionId: '', roleId: '' });
          this.toast.success($localize`:@@communication.sent:Queued for ${queued}:count: people.`);
          this.load();
        },
        error: (error: unknown) => {
          this.sending.set(false);
          this.errors.set(problemMessages(error));
        },
      });
  }

  /** Opens the detail of a delivery row (a click on the row). */
  protected select(row: DeliveryRow): void {
    this.selectedId.set(row.id);
  }

  /** The campus cell: the campus's name, "School-wide" for a message with no campus, "Removed campus" for a campus since deleted. */
  private campusCell(log: DeliveryLogDto): string {
    if (log.campusId == null) {
      return $localize`:@@communication.schoolWide:School-wide`;
    }
    return log.campusName ?? $localize`:@@communication.campusRemoved:Removed campus`;
  }

  protected retry(id: string): void {
    this.retryingId.set(id);
    this.deliveryLogs.retryDelivery(id).subscribe({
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
