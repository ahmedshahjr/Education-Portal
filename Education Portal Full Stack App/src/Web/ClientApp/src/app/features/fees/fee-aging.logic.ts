/** The aging bucket codes the server sends, in order. The labels are below, in the screen's language. */
export const AGING_BUCKETS = ['1-30', '31-60', '61-90', '91+'] as const;

/** A label for one bucket code. An unknown code shows as it came, so a new server bucket is never hidden. */
export function agingBucketLabel(bucket: string): string {
  switch (bucket) {
    case '1-30':
      return $localize`:@@fees.aging.bucket1To30:1 to 30 days overdue`;
    case '31-60':
      return $localize`:@@fees.aging.bucket31To60:31 to 60 days overdue`;
    case '61-90':
      return $localize`:@@fees.aging.bucket61To90:61 to 90 days overdue`;
    case '91+':
      return $localize`:@@fees.aging.bucket91Plus:Over 90 days overdue`;
    default:
      return bucket;
  }
}

/** The CSV download of the report for a campus, or of all campuses when none is chosen. The server checks the Export right. */
export function agingExportUrl(campusId: string | null): string {
  const query = campusId ? `?campusId=${encodeURIComponent(campusId)}` : '';
  return `/api/FeeAgingReport/export${query}`;
}
