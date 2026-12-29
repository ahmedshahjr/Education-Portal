import { BadgeTone } from '../../shared/components/status-badge/status-badge.component';
import { StudentStatus } from '../../web-api-client';

/** Joins a student's name parts, leaving out a missing middle name. */
export const fullName = (first: string, middle: string | null | undefined, last: string): string =>
  [first, middle, last].filter((part) => !!part && part.trim() !== '').join(' ');

/** True once a student has left the school: the record is kept, and no further change is allowed. */
export const hasLeftSchool = (status: StudentStatus): boolean =>
  status === StudentStatus.Withdrawn || status === StudentStatus.TransferredOut || status === StudentStatus.Graduated;

/** The status name, translated (the enum names are sent by the API). */
export function studentStatusLabel(status: StudentStatus): string {
  switch (status) {
    case StudentStatus.Active:
      return $localize`:@@students.statusActive:Active`;
    case StudentStatus.Suspended:
      return $localize`:@@students.statusSuspended:Suspended`;
    case StudentStatus.Withdrawn:
      return $localize`:@@students.statusWithdrawn:Withdrawn`;
    case StudentStatus.TransferredOut:
      return $localize`:@@students.statusTransferredOut:Transferred out`;
    case StudentStatus.Graduated:
      return $localize`:@@students.statusGraduated:Graduated`;
  }
}

export function studentStatusTone(status: StudentStatus): BadgeTone {
  switch (status) {
    case StudentStatus.Active:
      return 'success';
    case StudentStatus.Suspended:
      return 'warning';
    case StudentStatus.Graduated:
      return 'primary';
    default:
      return 'error';
  }
}
