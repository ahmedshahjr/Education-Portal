import { AbstractControl, ValidationErrors } from '@angular/forms';

/** The ages the server accepts for an enquiry (AdmissionEnquiry), repeated here so the form says so before sending. */
export const MIN_CHILD_AGE_YEARS = 3;
export const MAX_CHILD_AGE_YEARS = 30;

/** The yyyy-MM-dd day <paramref name="years"/> before today in UTC, the server's day. 29 February becomes 28 February. */
const yearsBeforeToday = (years: number): string => {
  const today = new Date();
  const year = today.getUTCFullYear() - years;
  const month = today.getUTCMonth();
  const lastDay = new Date(Date.UTC(year, month + 1, 0)).getUTCDate();
  return new Date(Date.UTC(year, month, Math.min(today.getUTCDate(), lastDay))).toISOString().slice(0, 10);
};

/** The same rule as AdmissionEnquiry.IsChildAgeInRange. An empty value is left to the required validator. */
export const childAgeValidator = (control: AbstractControl): ValidationErrors | null => {
  const value = control.value as string;
  if (!value) {
    return null;
  }
  const inRange = value <= yearsBeforeToday(MIN_CHILD_AGE_YEARS) && value > yearsBeforeToday(MAX_CHILD_AGE_YEARS + 1);
  return inRange ? null : { childAge: true };
};
