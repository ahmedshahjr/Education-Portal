import { OutPassStatus, StudentGuardianDto } from '../../web-api-client';

/** Mirrors HostelOutPass.ReasonMaxLength on the server (EDP-72). */
export const HOSTEL_OUT_PASS_REASON_MAX_LENGTH = 200;

/** Text for an out-pass state, in the user's language. */
export function outPassStatusText(status: OutPassStatus): string {
  switch (status) {
    case OutPassStatus.Requested:
      return $localize`:@@hostel.outPass.status.requested:Requested`;
    case OutPassStatus.Authorized:
      return $localize`:@@hostel.outPass.status.authorized:Authorized`;
    case OutPassStatus.Returned:
      return $localize`:@@hostel.outPass.status.returned:Returned`;
  }
}

/** The guardians a pass can be requested for: only those the student's record allows to collect them (the server refuses the others). */
export function collectingGuardians(guardians: readonly StudentGuardianDto[]): readonly StudentGuardianDto[] {
  return guardians.filter((guardian) => guardian.canCollectStudent);
}

/** The return must come after the time the boarder leaves; the server checks the same order. */
export function returnsAfterLeaving(outAt: Date, expectedReturnAt: Date): boolean {
  return expectedReturnAt.getTime() > outAt.getTime();
}
