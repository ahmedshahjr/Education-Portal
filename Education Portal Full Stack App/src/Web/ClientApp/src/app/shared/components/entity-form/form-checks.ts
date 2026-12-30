import { AbstractControl } from '@angular/forms';

/**
 * Shows every error of the form and moves to the first field that needs attention. True when the form can be sent.
 * `host` is the element the form is drawn in.
 */
export function readyToSave(form: AbstractControl, host: HTMLElement): boolean {
  if (form.valid) {
    return true;
  }
  form.markAllAsTouched();
  // The errors are drawn first: a field that a new message moved is still scrolled to its right place.
  setTimeout(() => {
    const field = host.querySelector<HTMLElement>('input.ng-invalid, textarea.ng-invalid, mat-select.ng-invalid');
    field?.focus({ preventScroll: true });
    (field?.closest('mat-form-field') ?? field)?.scrollIntoView?.({ block: 'center' });
  });
  return false;
}

/** The number of fields the form shows as wrong now. */
export function shownErrorCount(form: AbstractControl): number {
  const children = 'controls' in form ? Object.values(form.controls as Record<string, AbstractControl>) : [];
  return children.length > 0 ? children.reduce((sum, child) => sum + shownErrorCount(child), 0) : Number(form.invalid && form.touched);
}
