import { describe, expect, it } from 'vitest';
import { AccessRight, type ModuleCode } from '../../web-api-client';
import { MODULE_CODES } from '../modules/modules.service';
import { landingRouteFor, type LandingInput } from './landing-route';

type Grant = [ModuleCode, AccessRight];

/** A school user (not master, not administrator, not parent) who holds these grants, with every module switched on. */
const person = (grants: Grant[], overrides: Partial<LandingInput> = {}): string =>
  landingRouteFor({
    isMaster: false,
    isAdministrator: false,
    isParent: false,
    isStudent: false,
    canUse: (module, right) => grants.some(([m, r]) => m === module && r === right),
    ...overrides,
  });

const V = AccessRight.View;
const C = AccessRight.Create;
const E = AccessRight.Edit;

describe('landingRouteFor (the page after sign-in, by role)', () => {
  it('sends the master tenant to the schools list', () => {
    expect(person([], { isMaster: true, isAdministrator: true })).toBe('/schools');
  });

  it('sends a school administrator to the dashboard', () => {
    expect(person([], { isAdministrator: true })).toBe('/');
  });

  it('sends a parent to My children, whatever else they hold', () => {
    expect(person([[MODULE_CODES.students, V]], { isParent: true })).toBe('/my-children');
  });

  it('sends an HR Manager (Staff view, no Users & Roles) to the people list', () => {
    expect(person([[MODULE_CODES.staff, V], [MODULE_CODES.staff, E], [MODULE_CODES.hrPayroll, V]])).toBe('/people');
  });

  it('sends a Users & Roles viewer (not Staff) to the roles list', () => {
    expect(person([[MODULE_CODES.usersRoles, V]])).toBe('/roles');
  });

  it('sends an Admissions Officer to admissions', () => {
    expect(person([[MODULE_CODES.admissions, V], [MODULE_CODES.admissions, E], [MODULE_CODES.students, E]])).toBe('/admissions');
  });

  it('sends an Accountant to fee invoices', () => {
    expect(person([[MODULE_CODES.fees, V], [MODULE_CODES.fees, E], [MODULE_CODES.students, V]])).toBe('/fees/invoices');
  });

  it('sends a Teacher (timetable edit) to My teaching day', () => {
    expect(
      person([
        [MODULE_CODES.timetable, V],
        [MODULE_CODES.timetable, E],
        [MODULE_CODES.lms, V],
        [MODULE_CODES.lms, E],
        [MODULE_CODES.students, E],
      ]),
    ).toBe('/my-teaching-day');
  });

  it('sends a Student (LMS and timetable view only) to My day', () => {
    expect(
      person([
        [MODULE_CODES.timetable, V],
        [MODULE_CODES.lms, V],
        [MODULE_CODES.exams, V],
        [MODULE_CODES.attendance, V],
      ], { isStudent: true }),
    ).toBe('/my-student-day');
  });

  it('sends a student without the timetable right to the dashboard, not to a page they cannot open', () => {
    expect(person([[MODULE_CODES.lms, V]], { isStudent: true })).toBe('/');
  });

  it('sends a user who holds several areas (a principal) to the dashboard', () => {
    expect(
      person([
        [MODULE_CODES.staff, V],
        [MODULE_CODES.usersRoles, V],
        [MODULE_CODES.academicSetup, V],
        [MODULE_CODES.fees, V],
      ]),
    ).toBe('/');
  });

  it('sends a user with no rights to the dashboard', () => {
    expect(person([])).toBe('/');
  });

  it('only counts an area when its module is on (canUse is false when the module is off)', () => {
    // canUse answers false for a module that is off for the school, so no area matches.
    expect(person([[MODULE_CODES.staff, C]], { canUse: () => false })).toBe('/');
  });
});
