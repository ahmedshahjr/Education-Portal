import { DepartmentClearanceDto, ExitClearanceDto, ExitClearanceStatus, ExitDepartment, ExitType, UserDetailsDto, UserType } from '../../web-api-client';
import { dateKey, fromApiDate } from '../academic-calendar/academic-calendar.logic';

/** The label of an exit type, in the user's language. */
export function exitTypeLabel(type: ExitType): string {
  switch (type) {
    case ExitType.Resignation:
      return $localize`:@@exitClearances.type.resignation:Resignation`;
    case ExitType.Termination:
      return $localize`:@@exitClearances.type.termination:Termination`;
    default:
      return '';
  }
}

/** The label of an exit's status, in the user's language. */
export function exitStatusLabel(status: ExitClearanceStatus): string {
  switch (status) {
    case ExitClearanceStatus.InProgress:
      return $localize`:@@exitClearances.status.inProgress:In progress`;
    case ExitClearanceStatus.Cleared:
      return $localize`:@@exitClearances.status.cleared:All departments cleared`;
    case ExitClearanceStatus.Completed:
      return $localize`:@@exitClearances.status.completed:Completed`;
    default:
      return '';
  }
}

/** The label of a clearing department, in the user's language. */
export function exitDepartmentLabel(department: ExitDepartment): string {
  switch (department) {
    case ExitDepartment.Library:
      return $localize`:@@exitClearances.department.library:Library`;
    case ExitDepartment.Inventory:
      return $localize`:@@exitClearances.department.inventory:Inventory`;
    case ExitDepartment.Loans:
      return $localize`:@@exitClearances.department.loans:Loans`;
    default:
      return '';
  }
}

/** The sign-off of one department of an exit. */
export function departmentOf(exit: ExitClearanceDto, department: ExitDepartment): DepartmentClearanceDto {
  switch (department) {
    case ExitDepartment.Library:
      return exit.library;
    case ExitDepartment.Inventory:
      return exit.inventory;
    default:
      return exit.loans;
  }
}

/** A person who can be the subject of an exit: staff, teachers and principals, never students or parents. */
export function isStaffMember(person: UserDetailsDto): boolean {
  return person.userType !== UserType.Student && person.userType !== UserType.Parent;
}

/** The filters of the exits list. A null value means no filter on that field. */
export interface ExitFilter {
  campusId: string | null;
  status: ExitClearanceStatus | null;
  from: Date | null;
  to: Date | null;
}

/** The exits that match every filter. The server already sends them newest first, and the order is kept. */
export function filterExits(exits: readonly ExitClearanceDto[], filter: ExitFilter): readonly ExitClearanceDto[] {
  const from = filter.from ? dateKey(filter.from) : null;
  const to = filter.to ? dateKey(filter.to) : null;
  return exits.filter((exit) => {
    const day = dateKey(fromApiDate(exit.exitDate));
    return (filter.campusId === null || exit.campusId === filter.campusId)
      && (filter.status === null || exit.status === filter.status)
      && (from === null || day >= from)
      && (to === null || day <= to);
  });
}
