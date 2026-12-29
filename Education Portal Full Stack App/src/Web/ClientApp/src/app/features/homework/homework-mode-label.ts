import { AssignmentSubmissionMode } from '../../web-api-client';

export function homeworkModeLabel(mode: AssignmentSubmissionMode): string {
  return mode === AssignmentSubmissionMode.DigitalUpload
    ? $localize`:@@homework.modeDigital:Digital upload`
    : $localize`:@@homework.modePhysical:Physical notebook`;
}
