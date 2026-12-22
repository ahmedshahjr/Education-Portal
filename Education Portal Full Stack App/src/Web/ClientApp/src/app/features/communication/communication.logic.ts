import { OutboxChannel, OutboxStatus } from '../../web-api-client';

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
