import { BadgeTone } from '../../shared/components/status-badge/status-badge.component';
import { ExamTermDto, MarkSheetAction, MarkSheetStatus } from '../../web-api-client';

/** The name of a mark sheet's state, as every exam screen shows it. */
export function markSheetStatusLabel(status: MarkSheetStatus): string {
  switch (status) {
    case MarkSheetStatus.Draft:
      return $localize`:@@examTerms.statusDraft:Draft`;
    case MarkSheetStatus.Submitted:
      return $localize`:@@examTerms.statusSubmitted:Submitted`;
    case MarkSheetStatus.ReturnedForCorrection:
      return $localize`:@@examTerms.statusReturned:Returned for correction`;
    case MarkSheetStatus.Approved:
      return $localize`:@@examTerms.statusApproved:Approved`;
  }
}

/** The badge colour of a mark sheet's state: green is finished, amber waits for the principal, red goes back to the teacher. */
export function markSheetStatusTone(status: MarkSheetStatus): BadgeTone {
  switch (status) {
    case MarkSheetStatus.Draft:
      return 'primary';
    case MarkSheetStatus.Submitted:
      return 'warning';
    case MarkSheetStatus.ReturnedForCorrection:
      return 'error';
    case MarkSheetStatus.Approved:
      return 'success';
  }
}

/** The name of one step in a mark sheet's history. */
export function markSheetActionLabel(action: MarkSheetAction): string {
  switch (action) {
    case MarkSheetAction.Submitted:
      return $localize`:@@examTerms.stepSubmitted:Sent for review`;
    case MarkSheetAction.Approved:
      return $localize`:@@examTerms.statusApproved:Approved`;
    case MarkSheetAction.Returned:
      return $localize`:@@examTerms.stepReturned:Sent back`;
    case MarkSheetAction.Reopened:
      return $localize`:@@examTerms.stepReopened:Reopened`;
  }
}

export function termStatusLabel(term: Pick<ExamTermDto, 'isPublished'>): string {
  return term.isPublished ? $localize`:@@examTerms.termPublished:Published` : $localize`:@@examTerms.termNotPublished:Not published`;
}

export function termStatusTone(term: Pick<ExamTermDto, 'isPublished'>): BadgeTone {
  return term.isPublished ? 'success' : 'warning';
}
