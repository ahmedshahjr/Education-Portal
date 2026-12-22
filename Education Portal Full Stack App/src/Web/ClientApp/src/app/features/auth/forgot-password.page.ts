import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { RouterLink } from '@angular/router';
import { FormInputComponent } from '../../shared/components/form-input/form-input.component';
import { LanguageMenuComponent } from '../../shared/components/language-menu/language-menu.component';
import { identifierValidator } from '../../shared/validation/contact-validators';
import { RequestPasswordResetCommand, UsersClient } from '../../web-api-client';

/**
 * Asks for a password reset link (EDP-51). The page says the same thing whether or not an account matches the email or
 * phone, so it does not show which identifiers exist (ADR-004). The identifier is checked here with the server's rule.
 */
@Component({
  selector: 'app-forgot-password-page',
  imports: [ReactiveFormsModule, RouterLink, MatButtonModule, FormInputComponent, LanguageMenuComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './forgot-password.page.html',
  styleUrl: './forgot-password.page.scss',
})
export class ForgotPasswordPage {
  private readonly users = inject(UsersClient);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    identifier: ['', [Validators.required, Validators.maxLength(256), identifierValidator]],
  });

  protected readonly busy = signal(false);
  protected readonly sent = signal(false);
  protected readonly error = signal<string | null>(null);

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const { identifier } = this.form.getRawValue();
    this.error.set(null);
    this.busy.set(true);

    this.users.requestPasswordReset(new RequestPasswordResetCommand({ identifier: identifier.trim() })).subscribe({
      next: () => {
        this.busy.set(false);
        this.sent.set(true);
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.error.set(statusOf(error) === 429
          ? $localize`:@@forgotPassword.tooMany:Too many requests. Wait a minute and try again.`
          : $localize`:@@forgotPassword.failed:The request could not be sent. Try again.`);
      },
    });
  }
}

function statusOf(error: unknown): number | undefined {
  return typeof error === 'object' && error !== null && 'status' in error && typeof error.status === 'number'
    ? error.status
    : undefined;
}
