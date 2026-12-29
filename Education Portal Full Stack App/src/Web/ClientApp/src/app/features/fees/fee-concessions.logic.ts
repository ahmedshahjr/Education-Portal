import { FeeConcessionKind, FeeConcessionStatus, FeeDiscountType } from '../../web-api-client';

/** Limit of the reason of a concession, the same as the server's (FeeConcession). The form checks it before any request. */
export const CONCESSION_REASON_MAX_LENGTH = 500;

/** Limit of the academic year of a concession, the same as the server's (FeeConcession.AcademicYearMaxLength). */
export const CONCESSION_ACADEMIC_YEAR_MAX_LENGTH = 9;

/** A percentage discount cannot be more than the whole fee, the same as the server's rule. */
export const CONCESSION_MAX_PERCENT = 100;

/**
 * The amount a concession takes off a fee of this size (EDP-40 preview). A percentage is taken from the fee; an amount is
 * taken as it is. The discount never goes above the fee itself, and a fee of zero or less gives nothing.
 */
export function concessionDiscountOn(concession: { discountType: FeeDiscountType; value: number }, fee: number): number {
  if (!Number.isFinite(fee) || fee <= 0) {
    return 0;
  }

  const raw = concession.discountType === FeeDiscountType.Percent ? (fee * concession.value) / 100 : concession.value;
  return Math.round(Math.min(fee, raw) * 100) / 100;
}

/** The kind of concession as text for the table, in the page's language. */
export function concessionKindLabel(value: FeeConcessionKind): string {
  switch (value) {
    case FeeConcessionKind.Sibling:
      return $localize`:@@fees.concession.kind.sibling:Sibling`;
    case FeeConcessionKind.Merit:
      return $localize`:@@fees.concession.kind.merit:Merit`;
    case FeeConcessionKind.Need:
      return $localize`:@@fees.concession.kind.need:Need`;
    case FeeConcessionKind.StaffChild:
      return $localize`:@@fees.concession.kind.staffChild:Staff child`;
    case FeeConcessionKind.Waiver:
      return $localize`:@@fees.concession.kind.waiver:Waiver`;
    default:
      return String(value);
  }
}

/** What the list shows as status: the stored one, or Expired for an approved concession whose last day has passed. */
export const CONCESSION_EXPIRED = 'Expired';
export type ConcessionDisplayStatus = FeeConcessionStatus | typeof CONCESSION_EXPIRED;

/**
 * The status to show for a concession (EDP-40). Expiry is read from the dates, not stored: `today` is a yyyy-mm-dd day and
 * `validTo` arrives as UTC midnight of the last valid day.
 */
export function concessionDisplayStatus(concession: { status: FeeConcessionStatus; validTo: Date }, today: string): ConcessionDisplayStatus {
  return concession.status === FeeConcessionStatus.Approved && concession.validTo.toISOString().slice(0, 10) < today
    ? CONCESSION_EXPIRED
    : concession.status;
}

/** The status of a concession as text for the table. */
export function concessionStatusLabel(value: ConcessionDisplayStatus): string {
  switch (value) {
    case CONCESSION_EXPIRED:
      return $localize`:@@fees.concession.status.expired:Expired`;
    case FeeConcessionStatus.Pending:
      return $localize`:@@fees.concession.status.pending:Pending`;
    case FeeConcessionStatus.Approved:
      return $localize`:@@fees.concession.status.approved:Approved`;
    case FeeConcessionStatus.Rejected:
      return $localize`:@@fees.concession.status.rejected:Rejected`;
    case FeeConcessionStatus.Revoked:
      return $localize`:@@fees.concession.status.revoked:Revoked`;
    default:
      return String(value);
  }
}

/** The discount as text, for example "10%" or "500.00". */
export function concessionDiscountLabel(type: FeeDiscountType, value: number): string {
  return type === FeeDiscountType.Percent ? `${value}%` : value.toFixed(2);
}

/** The fee heads a concession applies to, by code; "All" when it names none (every fee head). */
export function concessionHeadsLabel(codes: readonly string[]): string {
  return codes.length > 0 ? codes.join(', ') : $localize`:@@fees.concession.allHeads:All`;
}
