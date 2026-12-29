import { FormGroupDirective } from '@angular/forms';

/**
 * Clears a sent form. Resetting through the form directive also clears its submitted state, so the emptied required fields do not
 * show as errors next to the success message.
 */
export function resetForm(form: { reset(value: object): void }, directive: FormGroupDirective | undefined, value: object): void {
  if (directive) {
    directive.resetForm(value);
  } else {
    form.reset(value);
  }
}
