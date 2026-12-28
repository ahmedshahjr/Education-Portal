import { AccessRight, type ModuleCode } from '../../web-api-client';
import { MODULE_CODES } from '../modules/modules.service';

/** What the landing route needs to know about the signed-in user. */
export interface LandingInput {
  readonly isMaster: boolean;
  readonly isAdministrator: boolean;
  readonly isParent: boolean;
  /** True when the module is on for the school and the user holds the right in it (the menu and guard question). */
  readonly canUse: (module: ModuleCode, right: AccessRight) => boolean;
}

/**
 * The page a user lands on after sign-in, chosen from the rights their roles give (the built-in roles in EDP-7).
 * One area matched means that area's page; no area, or several (a principal holds most rights), means the dashboard.
 * Each page is one the user's own guards allow, so a landing never bounces them to the access-denied screen.
 *
 * - master tenant: the master's schools list (unchanged)
 * - school administrator: the dashboard
 * - parent: My children
 * - HR Manager (Staff view, not Users & Roles): the people list
 * - Users & Roles view only: the roles list
 * - Admissions Officer (Admissions view): admissions
 * - Accountant (Fees view): fee invoices
 * - Academic Coordinator (Academic setup view): courses and enrolments
 * - Teacher (Timetable edit): My teaching day
 * - Student (LMS and Timetable view, no timetable edit): My day
 */
export function landingRouteFor(input: LandingInput): string {
  if (input.isMaster) {
    return '/schools';
  }
  if (input.isAdministrator) {
    return '/';
  }
  if (input.isParent) {
    return '/my-children';
  }

  const { canUse } = input;
  const areas: { route: string; matches: boolean }[] = [
    { route: '/people', matches: canUse(MODULE_CODES.staff, AccessRight.View) && !canUse(MODULE_CODES.usersRoles, AccessRight.View) },
    { route: '/roles', matches: canUse(MODULE_CODES.usersRoles, AccessRight.View) && !canUse(MODULE_CODES.staff, AccessRight.View) },
    { route: '/admissions', matches: canUse(MODULE_CODES.admissions, AccessRight.View) },
    { route: '/fees/invoices', matches: canUse(MODULE_CODES.fees, AccessRight.View) },
    { route: '/academics', matches: canUse(MODULE_CODES.academicSetup, AccessRight.View) },
    { route: '/my-teaching-day', matches: canUse(MODULE_CODES.timetable, AccessRight.Edit) },
    {
      route: '/my-student-day',
      matches:
        canUse(MODULE_CODES.timetable, AccessRight.View) &&
        canUse(MODULE_CODES.lms, AccessRight.View) &&
        !canUse(MODULE_CODES.timetable, AccessRight.Edit),
    },
  ];

  const matched = areas.filter((area) => area.matches);
  return matched.length === 1 ? matched[0].route : '/';
}
