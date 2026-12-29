/** The names of the fee and accounting KPI cards, by card key. A function, so the runtime translations are loaded first. */
export const feeKpiLabels = (): Readonly<Record<string, string>> => ({
  'fees-collected': $localize`:@@dashboard.kpi.feesCollected:Fees collected`,
  'fees-overdue': $localize`:@@dashboard.kpi.defaulters61Plus:Fees over 60 days overdue`,
  'fees-billed': $localize`:@@dashboard.kpi.feesBilled:Fees billed`,
  'cash-bank-position': $localize`:@@dashboard.kpi.cashBankPosition:Cash and bank position`,
  'profit-and-loss': $localize`:@@dashboard.kpi.profitAndLoss:Profit for the period`,
  'pending-concessions': $localize`:@@dashboard.kpi.pendingConcessions:Fee concessions to decide`,
  'fee-collection-rate': $localize`:@@dashboard.kpi.collectionRate:Fees collected of billed (%)`,
  'fees-not-due': $localize`:@@dashboard.kpi.feesNotDue:Fees not yet due`,
  'fees-overdue-1-30': $localize`:@@dashboard.kpi.overdue1To30:Fees 1 to 30 days overdue`,
  'fees-overdue-31-60': $localize`:@@dashboard.kpi.overdue31To60:Fees 31 to 60 days overdue`,
  'todays-counter-collection': $localize`:@@dashboard.kpi.todayCounter:Counter collection today`,
  'todays-online-collection': $localize`:@@dashboard.kpi.todayOnline:Online collection today`,
  'month-fees-collected': $localize`:@@dashboard.kpi.monthCollected:Collected this month`,
  'month-fees-billed': $localize`:@@dashboard.kpi.monthBilled:Billed this month (target)`,
  'unreconciled-payouts': $localize`:@@dashboard.kpi.unreconciledPayouts:Unreconciled gateway payouts`,
});

/** The screen each fee and accounting KPI card drills into. */
export const FEE_KPI_ROUTES: Readonly<Record<string, string>> = {
  'fees-collected': '/fees/receipts',
  'fees-overdue': '/fees/aging',
  'fees-billed': '/fees/invoices',
  'cash-bank-position': '/bank-reconciliation',
  'profit-and-loss': '/financial-reports',
  'pending-concessions': '/fees/concessions',
  'fee-collection-rate': '/fees/invoices',
  'fees-not-due': '/fees/aging',
  'fees-overdue-1-30': '/fees/aging',
  'fees-overdue-31-60': '/fees/aging',
  'todays-counter-collection': '/fees/receipts',
  'todays-online-collection': '/fees/receipts',
  'month-fees-collected': '/fees/receipts',
  'month-fees-billed': '/fees/invoices',
  'unreconciled-payouts': '/bank-reconciliation',
};
