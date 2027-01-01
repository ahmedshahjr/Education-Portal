import { HttpErrorResponse, HttpInterceptorFn, HttpResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, tap, throwError } from 'rxjs';
import { ConnectivityService } from './connectivity.service';

/** These calls answer 401 as a normal result, so that answer must not send the visitor to the login page. */
const ANONYMOUS_ANSWER_PATHS = ['/api/Users/me', '/api/Users/login'];

/**
 * Sends the session cookie with every API call, tracks unreachable-server errors for the offline banner, and sends the
 * visitor to the login page when the session has ended (for example after the 15-minute idle timeout).
 */
export const sessionInterceptor: HttpInterceptorFn = (req, next) => {
  const router = inject(Router);
  const connectivity = inject(ConnectivityService);

  return next(req.clone({ withCredentials: true })).pipe(
    tap((event) => {
      if (event instanceof HttpResponse) {
        connectivity.markReachable();
      }
    }),
    catchError((error: unknown) => {
      if (error instanceof HttpErrorResponse) {
        if (error.status === 0) {
          connectivity.markUnreachable();
        } else {
          connectivity.markReachable();
        }
        if (error.status === 401 && !isAnonymousAnswer(error.url) && !router.url.startsWith('/login')) {
          void router.navigate(['/login'], { queryParams: { returnUrl: router.url } });
        }
      }
      return throwError(() => error);
    })
  );
};

function isAnonymousAnswer(url: string | null): boolean {
  if (!url) {
    return false;
  }
  const path = new URL(url, window.location.origin).pathname;
  return ANONYMOUS_ANSWER_PATHS.some((answerPath) => path.endsWith(answerPath));
}
