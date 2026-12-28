import { PaymentMethod } from '../../web-api-client';
import { paymentMethodLabel } from './fee-counter.logic';
/** The aging bucket codes the server sends, in order. The labels are below, in the screen's language. */
export const AGING_BUCKETS = ['current', '1-30', '31-60', '61+'] as const;

/** The longest section name the aging filter accepts. Mirrors the server rule. */
export const AGING_SECTION_MAX_LENGTH = 50;

/** A label for one bucket code. An unknown code shows as it came, so a new server bucket is never hidden. */
export function agingBucketLabel(bucket: string): string {
  switch (bucket) {
    case 'current':
      return $localize`:@@fees.aging.bucketCurrent:Current, not yet due`;
    case '1-30':
      return $localize`:@@fees.aging.bucket1To30:1 to 30 days overdue`;
    case '31-60':
      return $localize`:@@fees.aging.bucket31To60:31 to 60 days overdue`;
    case '61+':
      return $localize`:@@fees.aging.bucket61Plus:61 days or more overdue`;
    default:
      return bucket;
  }
}

/**
 * The CSV download of the report with the same filters as the screen. Empty filters are left out.
 * The server checks the Export right.
 */
export function agingExportUrl(
  campusId: string | null,
  section: string,
  bucket: string | null,
  dueFrom: Date | null,
  dueTo: Date | null,
  method: string | null,
): string {
  const params = new URLSearchParams();
  if (campusId) {
    params.set('campusId', campusId);
  }
  if (section.trim()) {
    params.set('section', section.trim());
  }
  if (bucket) {
    params.set('bucket', bucket);
  }
  if (dueFrom) {
    params.set('dueFrom', dueFrom.toISOString());
  }
  if (dueTo) {
    params.set('dueTo', dueTo.toISOString());
  }
  if (method) {
    params.set('method', method);
  }
  const query = params.toString();
  return `/api/FeeAgingReport/export${query ? `?${query}` : ''}`;
}

/** The label of the payment mode of a student's last receipt, or an empty text when the student has none. */
export function lastModeLabel(method: string | null | undefined): string {
  if (!method) {
    return '';
  }
  const known = (Object.values(PaymentMethod) as string[]).includes(method);
  return known ? paymentMethodLabel(method as PaymentMethod) : method;
}
