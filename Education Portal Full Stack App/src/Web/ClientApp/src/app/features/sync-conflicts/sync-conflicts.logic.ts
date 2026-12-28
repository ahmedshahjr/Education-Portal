import { AbstractControl, ValidationErrors } from '@angular/forms';
import { ConflictResolution } from '../../web-api-client';

/** The resolution note length the server allows. Mirrors DualPaymentConflict.ResolutionReasonMaxLength. */
export const RESOLUTION_NOTE_MAX_LENGTH = 500;

/** The two lists of the conflict inbox. */
export type ConflictStatusFilter = 'open' | 'resolved';

/**
 * The resolution of a conflict as the server sent it. The generated client types the field as an empty class (its OpenAPI
 * schema is a oneOf with null), but the value on the wire is the enum name, so the page narrows it here.
 */
export function resolutionOf(conflict: { readonly resolution?: unknown }): ConflictResolution | undefined {
  const value = conflict.resolution;
  return typeof value === 'string' && (Object.values(ConflictResolution) as string[]).includes(value)
    ? (value as ConflictResolution)
    : undefined;
}

/** A conflict is resolved once the server has recorded its resolution time. */
export function isResolved(conflict: { readonly resolvedAt?: Date | null }): boolean {
  return !!conflict.resolvedAt;
}

/**
 * The resolution note, as the server checks it: required once trimmed, at most 500 characters. A whitespace-only note is
 * empty. Returns the error key the page shows, or null when the note is valid.
 */
export function resolutionNoteValidator(control: AbstractControl): ValidationErrors | null {
  const value = typeof control.value === 'string' ? control.value : '';
  const trimmed = value.trim();
  if (trimmed.length === 0) {
    return { required: true };
  }
  if (trimmed.length > RESOLUTION_NOTE_MAX_LENGTH) {
    return { maxlength: { requiredLength: RESOLUTION_NOTE_MAX_LENGTH, actualLength: trimmed.length } };
  }
  return null;
}
