import { FinalExamResult } from '../../web-api-client';

/**
 * The rules of the year-end promotion screen (EDP-38). They mirror the server's PromoteStudentsCommand rules so a wrong choice is
 * shown before anything is sent: the target class is on the same campus and in another academic year, and a repeat needs a repeat
 * class. The server checks everything again.
 */

/** What a promotion does with one student (the server's PromotionDecision, sent by name). */
export type PromotionChoice = 'Promote' | 'Repeat' | 'Graduate';

export const PROMOTION_CHOICES: readonly PromotionChoice[] = ['Promote', 'Repeat', 'Graduate'];

/** The class offering fields the rules need. */
export interface OfferingForPromotion {
  readonly id: string;
  readonly campusId: string | null | undefined;
  readonly academicYear: string;
}

/**
 * Whether a target class is valid for the source class: the same campus and a different academic year (the server's
 * EnsureSameCampusAndAnotherYear). Returns a key for the message, or null when it is valid.
 */
export function targetProblem(source: OfferingForPromotion | undefined, target: OfferingForPromotion | undefined): 'campus' | 'year' | null {
  if (!source || !target) {
    return null;
  }
  if ((source.campusId ?? null) !== (target.campusId ?? null)) {
    return 'campus';
  }
  if (source.academicYear === target.academicYear) {
    return 'year';
  }
  return null;
}

/** Whether a repeat choice needs a repeat class that is not chosen yet. */
export function repeatClassMissing(choices: readonly PromotionChoice[], repeatClassId: string | null): boolean {
  return repeatClassId === null && choices.includes('Repeat');
}

/** How many students each choice would move, for the summary shown before submitting. */
export function choiceCounts(choices: readonly PromotionChoice[]): Record<PromotionChoice, number> {
  const counts: Record<PromotionChoice, number> = { Promote: 0, Repeat: 0, Graduate: 0 };
  for (const choice of choices) {
    counts[choice] += 1;
  }
  return counts;
}

/**
 * The choice a student starts with: a failed student repeats, everyone else moves on. A pending result is not a failure, so it
 * starts as a promotion and the screen says how many results are still pending. The user can change every choice.
 */
export function suggestedChoice(finalResult: FinalExamResult): PromotionChoice {
  return finalResult === FinalExamResult.Fail ? 'Repeat' : 'Promote';
}
