import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { ApplicationConfig, inject, provideAppInitializer, provideBrowserGlobalErrorListeners } from '@angular/core';
import { MAT_DIALOG_DEFAULT_OPTIONS, MatDialogConfig } from '@angular/material/dialog';
import { MAT_FORM_FIELD_DEFAULT_OPTIONS } from '@angular/material/form-field';
import { MatPaginatorIntl } from '@angular/material/paginator';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { forkJoin } from 'rxjs';
import { routes } from './app.routes';
import { AuthService } from './core/auth/auth.service';
import { BrandingService } from './core/branding/branding.service';
import { LocalizedPaginatorIntl } from './core/i18n/paginator-intl';
import { timeZoneInterceptor } from './core/i18n/time-zone';
import { antiforgeryInterceptor } from './core/http/antiforgery.interceptor';
import { sessionInterceptor } from './core/http/session.interceptor';
import { API_BASE_URL } from './web-api-client';

export function getApiBaseUrl(): string {
  const url = document.getElementsByTagName('base')[0].href;
  return url.endsWith('/') ? url.slice(0, -1) : url;
}

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes, withComponentInputBinding()),
    provideHttpClient(withInterceptors([sessionInterceptor, antiforgeryInterceptor, timeZoneInterceptor])),
    { provide: API_BASE_URL, useFactory: getApiBaseUrl },
    { provide: MatPaginatorIntl, useClass: LocalizedPaginatorIntl },
    // A dialog never goes wider than a phone screen; its content scrolls inside it (EDP-126).
    { provide: MAT_DIALOG_DEFAULT_OPTIONS, useValue: { ...new MatDialogConfig(), maxWidth: 'calc(100vw - 24px)' } },
    // Every field is outlined, as the 40px field styles expect: the filled look clips its floating label at that height.
    { provide: MAT_FORM_FIELD_DEFAULT_OPTIONS, useValue: { appearance: 'outline' } },
    // The school's branding (picked by the server from this domain) and the session are known before the first page
    // shows, so even the sign-in page is in the school's colours.
    provideAppInitializer(() => forkJoin([inject(BrandingService).load(), inject(AuthService).initialize()])),
  ],
};
