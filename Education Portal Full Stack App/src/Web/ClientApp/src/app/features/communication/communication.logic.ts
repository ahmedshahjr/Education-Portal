import { EventAudience, OutboxChannel, OutboxStatus } from '../../web-api-client';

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
      return $localize`:@@communication.statusDeadLetter:Failed`;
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
