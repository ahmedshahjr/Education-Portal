import { FeeHeadDto, FeeScheduleDto, FeeTaxClassification } from '../../web-api-client';

/** Limits of a fee schedule, the same as the server's (FeeSchedule). The form checks them before any request is sent. */
export const FEE_SCHEDULE_ACADEMIC_YEAR_MAX_LENGTH = 9;
export const FEE_SCHEDULE_MIN_DUE_DAY = 1;
export const FEE_SCHEDULE_MAX_DUE_DAY = 28;
export const FEE_SCHEDULE_MAX_PERCENT = 100;

/**
 * The academic year after the given one, in the same form (2026-27 becomes 2027-28), or null when the year is not in that
 * form. Clone to Next Year copies the schedules to it (EDP-39).
 */
export function nextAcademicYear(year: string): string | null {
  const match = /^(\d{4})-(\d{2})$/.exec(year);
  if (match === null) {
    return null;
  }

  const start = Number(match[1]) + 1;
  return `${start}-${String((start + 1) % 100).padStart(2, '0')}`;
}

/** One fee head of a grade in the breakdown (EDP-39): its amount, its tax class and the sibling discount from rank 2. */
export interface GradeFeeLine {
  readonly feeHeadCode: string;
  readonly taxClassification: FeeTaxClassification | null;
  readonly amount: number;
  readonly siblingDiscount: number;
  readonly afterSibling: number;
}

export interface GradeBreakdown {
  readonly lines: readonly GradeFeeLine[];
  readonly total: number;
  readonly siblingDiscountTotal: number;
  readonly totalAfterSibling: number;
  /** The minor-unit decimals the amounts are shown with. */
  readonly decimals: number;
}

/** Whether the amount has no more decimals than the school's currency; true while the currency is not yet known. */
export function fitsCurrency(value: number, decimals: number | null): boolean {
  return decimals === null || roundMoney(value, decimals) === value;
}

/** Rounds an amount to the given number of minor-unit decimals (half away from zero for positive amounts). */
export function roundMoney(value: number, decimals: number): number {
  const factor = 10 ** decimals;
  return Math.round(value * factor) / factor;
}

/**
 * The fee of one grade for one year on one campus, head by head (EDP-39). The sibling discount is the schedule's percentage
 * taken from the amount, which applies to the second and later children; the preview shows the second child's fee. Tax is
 * shown as its class only; the tax amount is not computed here.
 */
export function gradeBreakdown(schedules: readonly FeeScheduleDto[], heads: readonly FeeHeadDto[]): GradeBreakdown {
  // The minor-unit decimals of the school's currency (EDP-39), taken from its country; every schedule of a school shares them.
  const decimals = schedules[0]?.currencyDecimals ?? 2;
  const round = (value: number) => roundMoney(value, decimals);
  const lines = schedules.map((s): GradeFeeLine => {
    const siblingDiscount = round((s.amount * s.siblingDiscountPercent) / 100);
    return {
      feeHeadCode: s.feeHeadCode,
      taxClassification: heads.find((h) => h.code === s.feeHeadCode)?.taxClassification ?? null,
      amount: s.amount,
      siblingDiscount,
      afterSibling: round(s.amount - siblingDiscount),
    };
  });

  const sum = (values: readonly number[]) => round(values.reduce((a, b) => a + b, 0));
  return {
    lines,
    total: sum(lines.map((l) => l.amount)),
    siblingDiscountTotal: sum(lines.map((l) => l.siblingDiscount)),
    totalAfterSibling: sum(lines.map((l) => l.afterSibling)),
    decimals,
  };
}

