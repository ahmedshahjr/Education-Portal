import { fromApiDate } from '../academic-calendar/academic-calendar.logic';
import { PayrollRunStatus, PayrollRunSummaryDto } from '../../web-api-client';

/** An approved or disbursed run is final: it has payslips and a bank file. */
export function isLockedRun(run: { status: PayrollRunStatus }): boolean {
  return run.status === PayrollRunStatus.Approved || run.status === PayrollRunStatus.Disbursed;
}

/** The billing month as a calendar day (the API sends midnight UTC, see fromApiDate). */
export function billingMonthOf(run: Pick<PayrollRunSummaryDto, 'billingMonth'>): Date {
  return fromApiDate(run.billingMonth);
}

export function payrollStatusLabel(status: PayrollRunStatus): string {
  switch (status) {
    case PayrollRunStatus.Approved:
      return $localize`:@@payrollRuns.status.approved:Approved`;
    case PayrollRunStatus.Disbursed:
      return $localize`:@@payrollRuns.status.disbursed:Disbursed`;
    default:
      return $localize`:@@payrollRuns.status.draft:Draft`;
  }
}
