import { OutboxStatus } from '../../web-api-client';

export const BROADCAST_TITLE_MAX_LENGTH = 200;
export const BROADCAST_BODY_MAX_LENGTH = 2000;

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
