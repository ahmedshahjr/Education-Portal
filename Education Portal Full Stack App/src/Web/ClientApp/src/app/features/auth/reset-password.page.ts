import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { problemMessages } from '../../core/http/problem-details';
import { FormInputComponent } from '../../shared/components/form-input/form-input.component';
import { LanguageMenuComponent } from '../../shared/components/language-menu/language-menu.component';
import { ResetPasswordCommand, UsersClient } from '../../web-api-client';
import { PASSWORD_MAX_LENGTH, PASSWORD_MIN_LENGTH } from '../schools/school-form.component';
import { passwordsMatch } from '../account/change-password.page';

/**
 * Sets a new password from the link in the email (EDP-51). The account and the token come from the URL fragment, which
 * the browser does not send to the server, and the page clears them from the address bar once read. The password follows
 * the policy: the same length limits as the server, checked here before a request is sent (SEC-AUTHN-03).
 */
@Component({
  selector: 'app-reset-password-page',
  imports: [ReactiveFormsModule, RouterLink, MatButtonModule, FormInputComponent, LanguageMenuComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './reset-password.page.html',
  styleUrl: './reset-password.page.scss',
})
export class ResetPasswordPage {
  private readonly users = inject(UsersClient);
  private readonly router = inject(Router);

  /** The account and the single-use token from the emailed link, or null when the link is incomplete. */
  private readonly link = readLink(inject(ActivatedRoute).snapshot.fragment);

  protected readonly linkValid = this.link !== null;

  protected readonly form = inject(FormBuilder).nonNullable.group(
    {
      newPassword: [
        '',
        [Validators.required, Validators.minLength(PASSWORD_MIN_LENGTH), Validators.maxLength(PASSWORD_MAX_LENGTH)],
      ],
      repeatPassword: ['', [Validators.required]],
    },
    { validators: passwordsMatch }
  );

  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected submit(): void {
    if (this.link === null || this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const { newPassword } = this.form.getRawValue();
    this.errors.set([]);
    this.busy.set(true);

    this.users.resetPassword(new ResetPasswordCommand({ ...this.link, newPassword })).subscribe({
      next: () => void this.router.navigateByUrl('/login'),
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}

/** Reads userId and token from the fragment, then clears the fragment from the address bar. */
function readLink(fragment: string | null): { userId: string; token: string } | null {
  if (fragment === null) {
    return null;
  }

  const params = new URLSearchParams(fragment);
  history.replaceState(history.state, '', location.pathname);

  const userId = params.get('userId');
  const token = params.get('token');
  return userId && token ? { userId, token } : null;
}
