import { ConflictResolution, SyncDirection } from '../../web-api-client';

/** The resolution the accountant chose, as the page shows it. */
export function resolutionLabel(resolution: ConflictResolution | undefined): string {
  switch (resolution) {
    case ConflictResolution.KeepCloudVersion:
      return $localize`:@@syncConflicts.resolutionKeepOnline:Kept the online payment`;
    case ConflictResolution.KeepCampusVersion:
      return $localize`:@@syncConflicts.resolutionKeepCampus:Kept the campus receipt`;
    case ConflictResolution.MarkResolved:
      return $localize`:@@syncConflicts.resolutionMarkResolved:Marked resolved`;
    default:
      return $localize`:@@syncConflicts.resolutionNone:Not resolved yet`;
  }
}

/** The status column: open or resolved. */
export function statusLabel(resolved: boolean): string {
  return resolved
    ? $localize`:@@syncConflicts.statusResolved:Resolved`
    : $localize`:@@syncConflicts.statusOpen:Open`;
}

/** The direction of a logged sync call, as the status table shows it. */
export function directionLabel(direction: SyncDirection): string {
  return direction === SyncDirection.Push
    ? $localize`:@@syncConflicts.directionPush:Campus to cloud`
    : $localize`:@@syncConflicts.directionPull:Cloud to campus`;
}
