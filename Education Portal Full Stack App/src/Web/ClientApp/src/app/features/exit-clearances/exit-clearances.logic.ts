import { DepartmentClearanceDto, ExitClearanceDto, ExitClearanceStatus, ExitDepartment, ExitType, UserDetailsDto, UserType } from '../../web-api-client';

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

/** The exits to show: all of them, or only those of the chosen campus. The server already sends them newest first. */
export function latestExits(exits: readonly ExitClearanceDto[], campusId: string | null): readonly ExitClearanceDto[] {
  return campusId === null ? exits : exits.filter((exit) => exit.campusId === campusId);
}
