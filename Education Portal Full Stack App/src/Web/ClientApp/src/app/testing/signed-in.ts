import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Provider } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { vi } from 'vitest';
import { AuthService } from '../core/auth/auth.service';
import { BrandingService } from '../core/branding/branding.service';
import { API_BASE_URL, BrandingDto } from '../web-api-client';

/** The generated client reads each response body as a Blob, which completes on a later macrotask. */
export const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });
const tick = () => new Promise((resolve) => setTimeout(resolve, 0));

/** Waits for the request to be made, then answers it, and lets the Blob body complete. */
export async function answer(http: HttpTestingController, match: (url: string) => boolean, body: unknown): Promise<void> {
  await vi.waitFor(() => http.expectOne((r) => match(r.url)).flush(json(body)));
  for (let i = 0; i < 5; i++) {
    await tick();
  }
}

export interface SignedInOptions {
  readonly administrator: boolean;
  readonly master: boolean;
  /** True when the account belongs to a person on the staff. */
  readonly staff?: boolean;
  readonly modules: string[];
  readonly rights?: { module: string; rights: { right: string; campusIds?: string[] }[] }[];
  /** Extra providers for the component under test, such as a faked dialog reference. */
  readonly providers?: Provider[];
}

/**
 * Configures the testing module with the real HttpClient, and signs in through the real AuthService, answering the
 * user, module and rights requests over HttpTestingController. Components then read the real services.
 */
export async function configureSignedIn(options: SignedInOptions): Promise<HttpTestingController> {
  TestBed.configureTestingModule({
    providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }, ...(options.providers ?? [])],
  });
  const http = TestBed.inject(HttpTestingController);
  const auth = TestBed.inject(AuthService);
  TestBed.inject(BrandingService).apply({ schoolName: 'Demo', isMaster: options.master, accentColor: '#763ebd' } as unknown as BrandingDto);

  auth.initialize().subscribe();
  await answer(http, (u) => u === '/api/Users/me', { userName: 'user@demo.localhost', roles: options.administrator ? ['Administrator'] : [], mustChangePassword: false });
  await answer(http, (u) => u.startsWith('/api/Modules/enabled'), options.modules);
  await answer(http, (u) => u === '/api/Users/me/rights', { modules: options.rights ?? [], isParent: false, isStaff: options.staff ?? false });
  return http;
}
