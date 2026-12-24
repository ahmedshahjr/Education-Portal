import type { BadgeTone } from '../../shared/components/status-badge/status-badge.component';
import { DeliveryLogDto, EventAudience, OutboxChannel, OutboxStatus } from '../../web-api-client';

export const BROADCAST_TITLE_MAX_LENGTH = 200;
export const BROADCAST_BODY_MAX_LENGTH = 1800;

/** Every delivery status, in the order the log filter lists them. */
export const DELIVERY_STATUSES: readonly OutboxStatus[] = [
  OutboxStatus.Queued,
  OutboxStatus.Retrying,
  OutboxStatus.Sent,
  OutboxStatus.DeadLetter,
];

/** A delivery status in the page's language. */
export function deliveryStatusLabel(status: OutboxStatus): string {
  switch (status) {
    case OutboxStatus.Queued:
      return $localize`:@@communication.statusQueued:Queued`;
    case OutboxStatus.Retrying:
      return $localize`:@@communication.statusRetrying:Retrying`;
    case OutboxStatus.Sent:
      return $localize`:@@communication.statusSent:Sent`;
    case OutboxStatus.DeadLetter:
      return $localize`:@@communication.statusDeadLetter:Dead letter`;
  }
}

/** The colour of a delivery status badge: a dead letter is an error, a sent message a success, a retry a warning. */
export function deliveryStatusTone(status: OutboxStatus): BadgeTone {
  switch (status) {
    case OutboxStatus.Sent:
      return 'success';
    case OutboxStatus.Retrying:
      return 'warning';
    case OutboxStatus.DeadLetter:
      return 'error';
    case OutboxStatus.Queued:
      return 'primary';
  }
}

/** How a message is delivered, in the page's language. */
export function deliveryChannelLabel(channel: OutboxChannel): string {
  switch (channel) {
    case OutboxChannel.Email:
      return $localize`:@@communication.channelEmail:Email`;
    case OutboxChannel.InApp:
      return $localize`:@@communication.channelInApp:In app`;
    case OutboxChannel.WhatsApp:
      return $localize`:@@communication.channelWhatsApp:WhatsApp`;
    case OutboxChannel.Sms:
      return $localize`:@@communication.channelSms:SMS`;
  }
}

/** Every channel a message can travel on, in the order the delivery log's channel filter lists them. */
export const DELIVERY_CHANNELS: readonly OutboxChannel[] = [OutboxChannel.InApp, OutboxChannel.Email, OutboxChannel.WhatsApp, OutboxChannel.Sms];

/** The last day a delivery log range may end on (the API's limit, so the day after it is still a valid date). */
export const DELIVERY_LOG_LAST_DAY = '9999-12-30';

/**
 * Whether a delivery log day range is one the API accepts (EDP-48): both ends are optional, the range may not end before it
 * starts, and its end may not pass the API's last day. Days are compared as `yyyy-MM-dd`, so no time zone is involved.
 */
export function isValidDeliveryRange(fromKey: string | null, toKey: string | null): boolean {
  if (fromKey !== null && toKey !== null && toKey < fromKey) {
    return false;
  }

  return toKey === null || toKey <= DELIVERY_LOG_LAST_DAY;
}

/** The message that explains a delivery log range the API would refuse, in the page's language. */
export function deliveryRangeMessage(): string {
  return $localize`:@@communication.rangeInvalid:The end date is before the start date.`;
}

/** How a broadcast's messages went, as one line in the page's language. */
export function broadcastSummary(sent: number, pending: number, failed: number): string {
  return $localize`:@@communication.summary:Sent ${sent}:SENT: · Waiting ${pending}:PENDING: · Failed ${failed}:FAILED:`;
}

/**
 * A broadcast's audience as the API sent it: the enum's name, or nothing for a broadcast sent before the audience was stored.
 * The generated client types a nullable enum as a plain object, so the value is read here, where the name is checked.
 */
export function audienceName(value: unknown): EventAudience | null {
  return typeof value === 'string' && (Object.values(EventAudience) as string[]).includes(value) ? (value as EventAudience) : null;
}

/** One step of a delivery's timeline: what happened, when (empty when no time is kept for it) and a short detail. */
export interface DeliveryTimelineStep {
  readonly label: string;
  readonly time: string;
  readonly detail: string;
}

/** Times and labels the timeline needs, already formatted by the page (so this stays free of the time zone). */
export interface DeliveryTimelineText {
  readonly queued: string;
  readonly nextAttempt: string;
  readonly sent: string;
  readonly deadLetter: string;
  readonly channelLabel: (channel: OutboxChannel) => string;
  readonly format: (value: Date) => string;
}

/**
 * The non-personal timeline of one delivery (EDP-48): when it was queued, how many attempts it has had, the next attempt
 * while it is retrying, when it was sent and by which channel, and the reason it became a dead letter. Only ids, statuses,
 * times and the short error code the API keeps are used: never the body or the recipient. The API keeps no time per attempt,
 * so the attempts are a count, not a list of times.
 */
export function deliveryTimeline(log: DeliveryLogDto, text: DeliveryTimelineText): readonly DeliveryTimelineStep[] {
  const steps: DeliveryTimelineStep[] = [
    { label: text.queued, time: text.format(log.created), detail: '' },
    { label: $localize`:@@communication.timelineAttempts:Attempts so far: ${log.attempts}:COUNT:`, time: '', detail: '' },
  ];

  if (log.lastError && log.status !== OutboxStatus.DeadLetter) {
    steps.push({ label: $localize`:@@communication.timelineLastError:Last error`, time: '', detail: log.lastError });
  }

  if (log.status === OutboxStatus.Retrying) {
    steps.push({ label: text.nextAttempt, time: text.format(log.nextAttemptAt), detail: '' });
  }

  if (log.sentAt) {
    const via = log.deliveredVia ?? log.channel;
    steps.push({ label: text.sent, time: text.format(log.sentAt), detail: $localize`:@@communication.timelineDeliveredVia:Delivered via ${text.channelLabel(via)}:CHANNEL:` });
  }

  if (log.status === OutboxStatus.DeadLetter && log.deadLetteredAt) {
    const reason = log.lastError ? log.lastError : $localize`:@@communication.timelineNoReason:No reason recorded`;
    steps.push({ label: text.deadLetter, time: text.format(log.deadLetteredAt), detail: reason });
  }

  return steps;
}
