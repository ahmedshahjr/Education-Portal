import { Directive } from '@angular/core';

/**
 * Isolates inherently left-to-right tokens (phone numbers, admission/ID codes, emails, amounts)
 * inside RTL layouts so symbols like "+92" never reorder to a trailing plus.
 */
@Directive({
  selector: '[appBidiLtr]',
  host: {
    dir: 'ltr',
    class: 'mm-bidi-ltr',
  },
})
export class BidiLtrDirective {}
