import { ChangeDetectionStrategy, Component, inject, input, output } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { domainValidator } from '../../shared/validation/domain-validators';
import { CountryDto, DataRegion } from '../../web-api-client';

/** Limits shared with the server (School.NameMaxLength, PasswordRules); the server checks everything again. */
export const SCHOOL_NAME_MAX_LENGTH = 200;
export const PASSWORD_MIN_LENGTH = 15;
export const PASSWORD_MAX_LENGTH = 128;
const GENERATED_PASSWORD_LENGTH = 20;


/** What the form asks to create. */
export interface NewSchool {
  readonly name: string;
  readonly domain: string;
  readonly countryId: string | null;
  readonly dataRegion: DataRegion | null;
  readonly administratorEmail: string;
  readonly administratorPassword: string;
}

/**
 * Adds a school with its domain, country, data region and first administrator. The administrator gets a one-time
 * password from the master tenant and must replace it at first sign-in. The checks mirror the server's (SEC-INPUT-01),
 * which has the final say, including the full password policy.
 */
@Component({
  selector: 'app-school-form',
  imports: [ReactiveFormsModule, MatCardModule, MatButtonModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './school-form.component.html',
  styleUrl: './school-form.component.css',
})
export class SchoolFormComponent {
  readonly countries = input.required<readonly CountryDto[]>();
  readonly saving = input(false);
  readonly errors = input<readonly string[]>([]);

  readonly save = output<NewSchool>();
  readonly cancel = output<void>();

  protected readonly regions = DataRegion;
  protected readonly nameMaxLength = SCHOOL_NAME_MAX_LENGTH;
  protected readonly passwordMaxLength = PASSWORD_MAX_LENGTH;

  protected readonly form = inject(FormBuilder).nonNullable.group({
    name: ['', [Validators.required, Validators.maxLength(SCHOOL_NAME_MAX_LENGTH)]],
    domain: ['', [Validators.required, domainValidator]],
    countryId: [null as string | null],
    dataRegion: [null as DataRegion | null],
    administratorEmail: ['', [Validators.required, Validators.email, Validators.maxLength(256)]],
    administratorPassword: [
      '',
      [Validators.required, Validators.minLength(PASSWORD_MIN_LENGTH), Validators.maxLength(PASSWORD_MAX_LENGTH)],
    ],
  });

  /** Fills in a random password from the browser's cryptographic generator, so the master need not invent one. */
  protected generatePassword(): void {
    const alphabet = 'ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789';
    const bytes = crypto.getRandomValues(new Uint32Array(GENERATED_PASSWORD_LENGTH));
    const password = Array.from(bytes, (value) => alphabet[value % alphabet.length]).join('');
    this.form.controls.administratorPassword.setValue(password);
    this.form.controls.administratorPassword.markAsTouched();
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    this.save.emit({
      ...value,
      name: value.name.trim(),
      domain: value.domain.trim().toLowerCase(),
      administratorEmail: value.administratorEmail.trim(),
    });
  }
}
