import { inject } from '@angular/core';
import { CanDeactivateFn } from '@angular/router';
import { Observable } from 'rxjs';
import { ConfirmationService } from '../confirm-dialog/confirmation.service';

/** A form page that can lose typed changes. */
export interface HasUnsavedChanges {
  /** True while something is typed and not saved. */
  hasUnsavedChanges(): boolean;
}

/** Asks before leaving a form page with unsaved changes. Put it on the route of every form page. */
export const unsavedChangesGuard: CanDeactivateFn<HasUnsavedChanges> = (page): boolean | Observable<boolean> =>
  page.hasUnsavedChanges() ? inject(ConfirmationService).askToLeave() : true;
