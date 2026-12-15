import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';
import { IdentityDocumentType } from '../../web-api-client';

/** The longest number any identity document is accepted with; mirrors IdentityDocumentRules.NumberMaxLength on the server. */
export const IDENTITY_NUMBER_MAX_LENGTH = 32;

/** The number formats the server accepts (IdentityDocumentRules). The UAE Iqama is not listed: its format is TODO. */
const FORMATS: Partial<Record<IdentityDocumentType, RegExp>> = {
  [IdentityDocumentType.Cnic]: /^[0-9]{5}-[0-9]{7}-[0-9]$/,
  [IdentityDocumentType.SaudiNationalId]: /^1[0-9]{9}$/,
  [IdentityDocumentType.SaudiIqama]: /^2[0-9]{9}$/,
  [IdentityDocumentType.EmiratesId]: /^784-?[0-9]{4}-?[0-9]{7}-?[0-9]$/,
};

/**
 * Checks an identity number against the chosen document, as the server does. A number needs a document and a document
 * needs a number. A document whose format is not confirmed yet is refused, so no number is guessed for it.
 */
export function identityNumberValidator(document: IdentityDocumentType | null): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const value = typeof control.value === 'string' ? control.value.trim() : '';
    if (!document) {
      return value === '' ? null : { documentRequired: true };
    }
    if (value === '') {
      return { required: true };
    }
    if (value.length > IDENTITY_NUMBER_MAX_LENGTH) {
      return { maxlength: true };
    }
    const format = FORMATS[document];
    if (!format) {
      return { notConfirmed: true };
    }
    return format.test(value) ? null : { identityNumber: true };
  };
}
