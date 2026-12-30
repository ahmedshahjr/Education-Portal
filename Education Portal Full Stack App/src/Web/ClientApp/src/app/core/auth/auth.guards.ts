import { inject } from '@angular/core';
import { CanActivateChildFn, CanActivateFn, Router } from '@angular/router';
import { BrandingService } from '../branding/branding.service';
import { ModulesService } from '../modules/modules.service';
import { isRouteForAudience } from '../layout/route-audience';
import { RightsService } from '../rights/rights.service';
import { AuthService } from './auth.service';
import type { AccessRight, ModuleCode } from '../../web-api-client';

/**
 * Sends visitors who are not signed in to the login page, and back here afterwards. An account that still has its
 * one-time password goes to the change-password page first (the server refuses everything else anyway).
 */
export const authGuard: CanActivateFn = (_route, state) => {
  const auth = inject(AuthService);
  if (!auth.isAuthenticated()) {
    return inject(Router).createUrlTree(['/login'], { queryParams: { returnUrl: state.url } });
  }
  return auth.mustChangePassword() ? inject(Router).createUrlTree(['/change-password']) : true;
};

/** Signed-in users only, including one that must still replace a one-time password (the change-password page). */
export const signedInGuard: CanActivateFn = (_route, state) => {
  return inject(AuthService).isAuthenticated()
    ? true
    : inject(Router).createUrlTree(['/login'], { queryParams: { returnUrl: state.url } });
};

/**
 * Keeps each user to the screens meant for them: the master portal never opens a school screen, and a parent or student
 * never opens a staff screen, even by typing the address (EDP-7). Module and right are checked by the route's own guards.
 */
export const audienceGuard: CanActivateChildFn = (route) => {
  const rights = inject(RightsService);
  const audience = {
    isAdministrator: inject(AuthService).isAdministrator(),
    isMaster: inject(BrandingService).isMaster(),
    isParent: rights.isParent(),
    isStudent: rights.isStudent(),
    isStaff: rights.isStaff(),
  };
  return isRouteForAudience(route.routeConfig?.path ?? '', audience) ? true : inject(Router).createUrlTree(['/access-denied']);
};

/** School administrators only. The server checks the role again on every request. */
export const administratorGuard: CanActivateFn = () => {
  return inject(AuthService).isAdministrator() ? true : inject(Router).createUrlTree(['/access-denied']);
};

/** Master tenant administrators only (the master portal). The server checks this again on every request. */
export const masterAdministratorGuard: CanActivateFn = () => {
  const isMasterAdministrator = inject(AuthService).isAdministrator() && inject(BrandingService).isMaster();
  return isMasterAdministrator ? true : inject(Router).createUrlTree(['/access-denied']);
};

/** Only when the module is switched on for the school (use on a module's routes). The server checks it again on every request. */
export const moduleGuard =
  (moduleKey: ModuleCode): CanActivateFn =>
  () =>
    inject(ModulesService).isEnabled(moduleKey) ? true : inject(Router).createUrlTree(['/access-denied']);

/** Only for a parent (their person is a parent). The server returns only their own children regardless. */
export const parentGuard: CanActivateFn = () => (inject(RightsService).isParent() ? true : inject(Router).createUrlTree(['/access-denied']));

/** Only for a student (their person is a student). The server returns only their own records regardless. */
export const studentGuard: CanActivateFn = () => (inject(RightsService).isStudent() ? true : inject(Router).createUrlTree(['/access-denied']));

/** Only when the signed-in user has the right in at least one module. For features that span modules. The server checks each request. */
export const anyRightGuard =
  (right: AccessRight): CanActivateFn =>
  () =>
    inject(RightsService).canAnywhere(right) ? true : inject(Router).createUrlTree(['/access-denied']);

/** Only when the signed-in user has the right in the module (on any campus). The server checks it again on every request. */
export const rightsGuard =
  (moduleKey: ModuleCode, right: AccessRight): CanActivateFn =>
  () =>
    inject(RightsService).can(moduleKey, right) ? true : inject(Router).createUrlTree(['/access-denied']);
