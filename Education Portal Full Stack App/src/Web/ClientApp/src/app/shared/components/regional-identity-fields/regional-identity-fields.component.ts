import { ChangeDetectionStrategy, Component, effect, input } from '@angular/core';
import { FormGroup, ReactiveFormsModule } from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { IdentityDocumentType } from '../../../web-api-client';
import {
  identityDocumentLabel,
  identityNumberValidator,
  IDENTITY_NUMBER_MAX_LENGTH,
} from '../../validation/identity-number-validators';

/**
 * The identity document and number of a person, shown only when the school's country pack asks for documents (EDP-5).
 * Every form that captures a person's identity uses this component, so the choices, the labels and the client mirror of
 * the server's format rules are the same everywhere. The parent form holds the two controls `identityDocument` and
 * `identityNumber`.
 */
@Component({
  selector: 'app-regional-identity-fields',
  imports: [ReactiveFormsModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './regional-identity-fields.component.html',
  styleUrl: './regional-identity-fields.component.css',
})
export class RegionalIdentityFieldsComponent {
  /** The identity documents the school's country pack asks for; empty shows nothing. */
  readonly documents = input.required<readonly IdentityDocumentType[]>();

  /** The parent form that holds the `identityDocument` and `identityNumber` controls. */
  readonly group = input.required<FormGroup>();

  protected readonly identityNumberMaxLength = IDENTITY_NUMBER_MAX_LENGTH;

  constructor() {
    // The number's format depends on the chosen document, so its check is rebuilt whenever the document changes.
    effect((onCleanup) => {
      const group = this.group();
      const subscription = group.controls['identityDocument'].valueChanges.subscribe((document: IdentityDocumentType | null) => {
        group.controls['identityNumber'].setValidators([identityNumberValidator(document)]);
        group.controls['identityNumber'].updateValueAndValidity();
      });
      onCleanup(() => subscription.unsubscribe());
    });
  }

  /** The document's name as the forms show it. */
  protected documentLabel(document: IdentityDocumentType): string {
    return identityDocumentLabel(document);
  }
}
