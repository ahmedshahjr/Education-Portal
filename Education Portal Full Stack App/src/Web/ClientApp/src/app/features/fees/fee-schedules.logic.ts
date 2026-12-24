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
}

/**
 * The fee of one grade for one year on one campus, head by head (EDP-39). The sibling discount is the schedule's percentage
 * taken from the amount, which applies to the second and later children; the preview shows the second child's fee. Tax is
 * shown as its class only; the tax amount is not computed here.
 */
export function gradeBreakdown(schedules: readonly FeeScheduleDto[], heads: readonly FeeHeadDto[]): GradeBreakdown {
  const lines = schedules.map((s): GradeFeeLine => {
    const siblingDiscount = Math.round((s.amount * s.siblingDiscountPercent)) / 100;
    return {
      feeHeadCode: s.feeHeadCode,
      taxClassification: heads.find((h) => h.code === s.feeHeadCode)?.taxClassification ?? null,
      amount: s.amount,
      siblingDiscount: Math.round(siblingDiscount * 100) / 100,
      afterSibling: Math.round((s.amount - siblingDiscount) * 100) / 100,
    };
  });

  const sum = (values: readonly number[]) => Math.round(values.reduce((a, b) => a + b, 0) * 100) / 100;
  return {
    lines,
    total: sum(lines.map((l) => l.amount)),
    siblingDiscountTotal: sum(lines.map((l) => l.siblingDiscount)),
    totalAfterSibling: sum(lines.map((l) => l.afterSibling)),
  };
}

