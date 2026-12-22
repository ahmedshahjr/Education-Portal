import { inject } from '@angular/core';
import { CanMatchFn, Router } from '@angular/router';
import { map } from 'rxjs/operators';
import { AuthService } from '../../core/auth/auth.service';
import { PublicSiteStore } from './public-site.store';

/**
 * Chooses what the root address shows. A signed-in user gets the app (this match is skipped). An anonymous visitor gets
 * the school's published microsite, or the sign-in page when the school has not published one.
 */
export const publicSiteMatchGuard: CanMatchFn = () => {
  if (inject(AuthService).isAuthenticated()) {
    return false;
  }

  const router = inject(Router);
  return inject(PublicSiteStore)
    .load()
    .pipe(map((site) => (site ? true : router.createUrlTree(['/login']))));
};
