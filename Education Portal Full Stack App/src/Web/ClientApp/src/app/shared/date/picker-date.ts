import { AbstractControl, FormControl, TouchedChangeEvent } from '@angular/forms';
import { ErrorStateMatcher } from '@angular/material/core';
import { dateKey } from '../../features/academic-calendar/academic-calendar.logic';

/**
 * The `Date` already given for each `yyyy-MM-dd`. A template binding compares its value by identity, so a new `Date` on every
 * change-detection pass would fail the dev-mode check; the same key always returns the same object.
 */
const pickerDates = new Map<string, Date>();

/**
 * Converts a calendar date kept as `yyyy-MM-dd` (the form and API format) to the `Date` a Material datepicker shows.
 * Built at local midnight, so the picked day is the day the text names in every time zone.
 */
export function toPickerDate(key: string | null | undefined): Date | null {
  if (!key) return null;
  let day = pickerDates.get(key);
  if (!day) {
    day = new Date(`${key}T00:00:00`);
    pickerDates.set(key, day);
  }
  return day;
}

/** Converts a datepicker value back to `yyyy-MM-dd`; an empty picker is an empty string. */
export function fromPickerDate(day: Date | null | undefined): string {
  return day ? dateKey(day) : '';
}

const pickers = new WeakMap<AbstractControl, FormControl<Date | null>>();

/**
 * The control a datepicker input is bound to. Material shows a field's error and its touched state only for an input with a
 * form control, so the picker binds this `Date` control, which mirrors the page's `yyyy-MM-dd` control (the source of truth
 * for the validators and the requests). Cached per source control, so the template binding keeps its identity.
 */
export function pickerControl(source: AbstractControl<string | null>): FormControl<Date | null> {
  let picker = pickers.get(source);
  if (!picker) {
    picker = new FormControl<Date | null>(toPickerDate(source.value));
    const mirror = picker;
    source.valueChanges.subscribe((value) => mirror.setValue(toPickerDate(value), { emitEvent: false }));
    mirror.valueChanges.subscribe((day) => {
      const key = fromPickerDate(day);
      if (key !== (source.value ?? '')) source.setValue(key);
    });
    mirror.events.subscribe((event) => {
      if (event instanceof TouchedChangeEvent && event.touched) source.markAsTouched();
    });
    pickers.set(source, picker);
  }
  return picker;
}

const errorMatchers = new WeakMap<AbstractControl, ErrorStateMatcher>();

/** The error state of a datepicker input: the source control's error, shown once the control is touched (as a bound input shows it). */
export function pickerErrorState(control: AbstractControl): ErrorStateMatcher {
  let matcher = errorMatchers.get(control);
  if (!matcher) {
    matcher = { isErrorState: (_bound, form) => control.invalid && (control.touched || !!form?.submitted) };
    errorMatchers.set(control, matcher);
  }
  return matcher;
}
