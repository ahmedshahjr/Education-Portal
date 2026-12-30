/** Who a screen is for. The server enforces the same rules on every request; the app only hides or blocks what would be refused. */
export type NavAccess =
  | 'everyone'
  | 'administrator'
  | 'school-administrator'
  | 'school-member'
  | 'school-user'
  | 'master-administrator'
  | 'parent'
  | 'student'
  | 'staff-member';

/** What decides which screens a signed-in user belongs to, before any module or right is looked at. */
export interface Audience {
  readonly isAdministrator: boolean;
  readonly isMaster: boolean;
  readonly isParent: boolean;
  readonly isStudent: boolean;
  readonly isStaff: boolean;
}

export function isInAudience(access: NavAccess, { isAdministrator, isMaster, isParent, isStudent, isStaff }: Audience): boolean {
  switch (access) {
    case 'everyone':
      return true;
    case 'parent':
      return isParent;
    case 'student':
      return isStudent;
    case 'staff-member':
      // The teacher portal is for a person on the staff; the school's owner account has none.
      return !isMaster && isStaff;
    case 'administrator':
      return isAdministrator;
    case 'school-administrator':
      return isAdministrator && !isMaster;
    case 'school-member':
      // Anyone of a school, parents and students included. The master portal has platform screens only.
      return !isMaster;
    case 'school-user':
      // A parent or student holds View rights for their own portal only, so those rights open no staff screen.
      return !isMaster && !((isParent || isStudent) && !isAdministrator);
    case 'master-administrator':
      return isAdministrator && isMaster;
  }
}
