import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { landingRouteFor } from '../../core/auth/landing-route';
import { BrandingService } from '../../core/branding/branding.service';
import { ModulesService } from '../../core/modules/modules.service';
import { RightsService } from '../../core/rights/rights.service';
import { problemMessages } from '../../core/http/problem-details';
import { FormInputComponent } from '../../shared/components/form-input/form-input.component';
import { LanguageMenuComponent } from '../../shared/components/language-menu/language-menu.component';
import { PASSWORD_MAX_LENGTH, PASSWORD_MIN_LENGTH } from '../schools/school-form.component';

/**
 * Lets the signed-in user replace their password. An account created with a one-time password is sent here first and
 * can do nothing else until it has its own password; the server enforces that on every request. The new password
 * follows the password policy, which the server checks in full (SEC-AUTHN-03).
 */
@Component({
  selector: 'app-change-password-page',
  imports: [ReactiveFormsModule, RouterLink, MatCardModule, MatButtonModule, FormInputComponent, LanguageMenuComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './change-password.page.html',
  styleUrl: './change-password.page.scss',
})
export class ChangePasswordPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly branding = inject(BrandingService);
  private readonly rights = inject(RightsService);
  private readonly modules = inject(ModulesService);

  /** True when the account still has its one-time password, so this page is the only one it can use. */
  protected readonly required = computed(() => this.auth.mustChangePassword());

  protected readonly form = inject(FormBuilder).nonNullable.group(
    {
      currentPassword: ['', [Validators.required, Validators.maxLength(PASSWORD_MAX_LENGTH)]],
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
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const { currentPassword, newPassword } = this.form.getRawValue();
    this.errors.set([]);
    this.busy.set(true);

    this.auth.changePassword(currentPassword, newPassword).subscribe({
      // The account is reloaded by changePassword, so the landing page is the one the user's role gets at sign-in (EDP-115).
      next: () => void this.router.navigateByUrl(this.landing()),
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }

  private landing(): string {
    return landingRouteFor({
      isMaster: this.branding.isMaster(),
      isAdministrator: this.auth.isAdministrator(),
      isParent: this.rights.isParent(),
      isStudent: this.rights.isStudent(),
      canUse: (module, right) => this.modules.isEnabled(module) && this.rights.can(module, right),
    });
  }

  protected signOut(): void {
    this.auth.signOut().subscribe({ next: () => void this.router.navigateByUrl('/login') });
  }
}

/** The two new-password fields must hold the same text. */
export function passwordsMatch(group: AbstractControl): ValidationErrors | null {
  const value = group.value as { newPassword?: string; repeatPassword?: string };
  return value.newPassword === value.repeatPassword ? null : { mismatch: true };
}
