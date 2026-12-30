import { Location } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { landingRouteFor } from '../../core/auth/landing-route';
import { BrandingService } from '../../core/branding/branding.service';
import { LocaleService } from '../../core/i18n/locale.service';
import { ModulesService } from '../../core/modules/modules.service';
import { RightsService } from '../../core/rights/rights.service';
import { FormInputComponent } from '../../shared/components/form-input/form-input.component';
import { LanguageMenuComponent } from '../../shared/components/language-menu/language-menu.component';
import { TrialBannerComponent } from '../../shared/components/trial-banner/trial-banner.component';
import { identifierValidator } from '../../shared/validation/contact-validators';
import { SubscriptionsClient } from '../../web-api-client';

/**
 * The theme's sign-in page, themed for the school that owns this domain before anyone signs in. Only that school's
 * accounts can sign in here; the server refuses the rest with the same message as a wrong password.
 */
@Component({
  selector: 'app-login-page',
  imports: [ReactiveFormsModule, RouterLink, MatButtonModule, FormInputComponent, LanguageMenuComponent, TrialBannerComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './login.page.html',
  styleUrl: './login.page.scss',
})
export class LoginPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly location = inject(Location);
  private readonly route = inject(ActivatedRoute);
  private readonly locale = inject(LocaleService);
  private readonly subscriptions = inject(SubscriptionsClient);
  protected readonly branding = inject(BrandingService);
  private readonly rights = inject(RightsService);
  private readonly modules = inject(ModulesService);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    identifier: ['', [Validators.required, Validators.maxLength(256), identifierValidator]],
    password: ['', [Validators.required]],
  });

  protected readonly error = signal<string | null>(null);
  protected readonly busy = signal(false);

  /** The days left of the host school's free trial, or null when it has none. Shown as a banner above the sign-in form. */
  protected readonly trialDays = signal<number | null>(null);

  constructor() {
    this.subscriptions.getTrialNotice().subscribe({
      next: (notice) => this.trialDays.set(notice.isTrial ? notice.daysRemaining : null),
      error: () => this.trialDays.set(null), // no banner when the notice cannot be read; sign-in does not depend on it
    });
  }

  /** After sign-in: the page asked for, else the landing page of the user's role (EDP-7, see landingRouteFor). */
  private destination(): string {
    const returnUrl = this.route.snapshot.queryParamMap.get('returnUrl');
    if (returnUrl) {
      return localReturnUrl(returnUrl);
    }

    return landingRouteFor({
      isMaster: this.branding.isMaster(),
      isAdministrator: this.auth.isAdministrator(),
      isParent: this.rights.isParent(),
      isStudent: this.rights.isStudent(),
      canUse: (module, right) => this.modules.isEnabled(module) && this.rights.can(module, right),
    });
  }

  /**
   * Opens the page after sign-in. The account's own locale now applies (see LocaleService). When it differs from this
   * page's, the browser loads that page afresh, once: opening it here first would show it in the old locale and then
   * reload it under the user's hands.
   */
  private async openDestination(): Promise<void> {
    const localeChanged = await firstValueFrom(this.locale.localeChangedBySignIn()).catch(() => false);
    const destination = this.destination();
    if (localeChanged) {
      this.location.replaceState(destination);
      this.locale.reloadPage();
      return;
    }

    await this.router.navigateByUrl(destination);
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const { identifier, password } = this.form.getRawValue();
    this.error.set(null);
    this.busy.set(true);

    this.auth.signIn(identifier, password).subscribe({
      next: () => void this.openDestination(),
      error: (error: unknown) => {
        this.busy.set(false);
        this.error.set(messageFor(statusOf(error)));
      },
    });
  }
}

/** Only paths inside this app are followed after sign-in, never another site (SEC-INPUT-07). */
export function localReturnUrl(returnUrl: string | null): string {
  return returnUrl && returnUrl.startsWith('/') && !returnUrl.startsWith('//') && !returnUrl.startsWith('/\\')
    ? returnUrl
    : '/';
}

/** A wrong password, an unknown email, another school's account and a locked account all get the same message. */
function messageFor(status: number | undefined): string {
  switch (status) {
    case 401:
      return $localize`:@@login.invalid:Invalid email or password.`;
    case 429:
      return $localize`:@@login.tooMany:Too many sign-in attempts. Wait a minute and try again.`;
    default:
      return $localize`:@@login.failed:Sign-in failed. Reload the page and try again.`;
  }
}

function statusOf(error: unknown): number | undefined {
  return typeof error === 'object' && error !== null && 'status' in error && typeof error.status === 'number'
    ? error.status
    : undefined;
}
