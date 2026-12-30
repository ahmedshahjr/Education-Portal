import { FormControl, Validators } from '@angular/forms';

/** The longest reason for linking or unlinking a student. Mirrors `StudentProfile.HouseholdLinkReasonMaxLength` on the server. */
export const HOUSEHOLD_REASON_MAX_LENGTH = 500;

/** The reason kept in the audit trail when a student joins or leaves a household. Blanks alone are refused, as on the server. */
export const householdReasonControl = (): FormControl<string> =>
  new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.pattern(/\S/), Validators.maxLength(HOUSEHOLD_REASON_MAX_LENGTH)] });
