import { Location } from '@angular/common';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { BrandingService } from '../../core/branding/branding.service';
import { PAGE_RELOAD } from '../../core/i18n/locale.service';
import { BrandingDto } from '../../web-api-client';
import { localReturnUrl, LoginPage } from './login.page';

describe('LoginPage', () => {
  const reload = vi.fn();

  beforeEach(() => {
    reload.mockReset();
    TestBed.configureTestingModule({
      imports: [LoginPage],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), { provide: PAGE_RELOAD, useValue: reload }],
    });
    TestBed.inject(BrandingService).apply(
      new BrandingDto({ schoolName: 'Demo School', isMaster: false, accentColor: '#00a1ff', sidebarColor: undefined, logoVersion: undefined, faviconVersion: undefined })
    );
  });

  it("welcomes the visitor with the school's name before sign-in", async () => {
    const fixture = TestBed.createComponent(LoginPage);
    await fixture.whenStable();

    expect(fixture.nativeElement.querySelector('h1').textContent).toContain('Welcome to Demo School');
  });

  it('renders the decorative geometric motif with aria-hidden', async () => {
    const fixture = TestBed.createComponent(LoginPage);
    await fixture.whenStable();

    const decor = fixture.nativeElement.querySelector('.mm-auth-decor') as HTMLElement | null;
    expect(decor).not.toBeNull();
    expect(decor?.getAttribute('aria-hidden')).toBe('true');
    expect(decor?.querySelector('.mm-auth-decor__ring')).not.toBeNull();
    expect(decor?.querySelector('svg.mm-auth-decor__mark')).not.toBeNull();
  });

  it('accepts an international phone number and refuses a national one before any request', async () => {
    const fixture = TestBed.createComponent(LoginPage);
    await fixture.whenStable();
    const element: HTMLElement = fixture.nativeElement;
    const http = TestBed.inject(HttpTestingController);

    setValue(element, '#identifier', '0300 1234567');
    setValue(element, '#password', 'not the password');
    element.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
    fixture.detectChanges();

    expect(element.querySelector('mat-error')?.textContent).toContain('country code');
    expect(http.match('/api/Users/login')).toHaveLength(0);

    setValue(element, '#identifier', '+92 300 1234567');
    element.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
    const request = http.expectOne('/api/Users/login');
    expect(String(request.request.body)).toContain('"identifier":"+92 300 1234567"');
    request.flush(new Blob([JSON.stringify({ modules: [] })], { type: 'application/json' }));
  });

  it('sends an email whose host has no dot, as the server accepts it', async () => {
    const fixture = TestBed.createComponent(LoginPage);
    await fixture.whenStable();
    const element: HTMLElement = fixture.nativeElement;

    setValue(element, '#identifier', 'administrator@localhost');
    setValue(element, '#password', 'not the password');
    element.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();

    TestBed.inject(HttpTestingController).expectOne('/api/Users/login');
  });

  it('shows the same error for any refused sign-in', async () => {
    const fixture = TestBed.createComponent(LoginPage);
    await fixture.whenStable();
    const element: HTMLElement = fixture.nativeElement;

    setValue(element, '#identifier', 'someone@demo.localhost');
    setValue(element, '#password', 'not the password');
    element.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
    TestBed.inject(HttpTestingController)
      .expectOne('/api/Users/login')
      .flush(new Blob([JSON.stringify({ detail: 'Invalid email or password.' })], { type: 'application/problem+json' }), { status: 401, statusText: 'Unauthorized' });

    // The error body arrives as a Blob and is read asynchronously.
    await vi.waitFor(async () => {
      await fixture.whenStable();
      expect(element.querySelector('#login-error')?.textContent).toContain('Invalid email or password.');
    });
  });
});

describe('LoginPage language after sign-in', () => {
  const reload = vi.fn();

  beforeEach(() => {
    reload.mockReset();
    TestBed.configureTestingModule({
      imports: [LoginPage],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), { provide: PAGE_RELOAD, useValue: reload }],
    });
  });

  for (const [saved, reloads] of [['ur', true], ['en', false]] as const) {
    it(`${reloads ? 'reloads' : 'does not reload'} when the account's saved language is ${saved}`, async () => {
      const location = TestBed.inject(Location);
      location.go('/login');
      const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl');
      const fixture = TestBed.createComponent(LoginPage);
      await fixture.whenStable();
      const element: HTMLElement = fixture.nativeElement;
      const backend = TestBed.inject(HttpTestingController);

      setValue(element, '#identifier', 'teacher@demo.localhost');
      setValue(element, '#password', 'a long enough password');
      element.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
      backend.expectOne('/api/Users/login').flush(new Blob([JSON.stringify(true)], { type: 'application/json' }));

      await vi.waitFor(() => {
        for (const request of backend.match('/api/Users/me')) {
          request.flush(new Blob([JSON.stringify({ userName: 'teacher@demo.localhost', roles: [] })], { type: 'application/json' }));
        }
        for (const request of backend.match('/api/Modules/enabled')) {
          request.flush(new Blob([JSON.stringify([])], { type: 'application/json' }));
        }
        for (const request of backend.match('/api/Users/me/rights')) {
          request.flush(new Blob([JSON.stringify({ modules: [] })], { type: 'application/json' }));
        }
        for (const request of backend.match('/api/Branding')) {
          request.flush(new Blob([JSON.stringify(schoolBranding)], { type: 'application/json' }));
        }
        backend
          .expectOne('/api/Localization')
          .flush(
            new Blob([JSON.stringify({ language: saved, culture: saved, languages: [{ code: 'en' }], timeZone: 'UTC' })], {
              type: 'application/json',
            })
          );
      });

      if (reloads) {
        await vi.waitFor(() => expect(reload).toHaveBeenCalledOnce());
        // The page is loaded once, at its address: it is never drawn first in the old language.
        expect(navigate).not.toHaveBeenCalled();
        expect(location.path()).not.toBe('/login');
      } else {
        await new Promise((resolve) => setTimeout(resolve, 20));
        expect(reload).not.toHaveBeenCalled();
        expect(navigate).toHaveBeenCalledOnce();
      }
    });
  }
});

describe('LoginPage branding after sign-in on the master address', () => {
  it("shows the signed-in school's branding in place of the master's", async () => {
    TestBed.configureTestingModule({
      imports: [LoginPage],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), { provide: PAGE_RELOAD, useValue: vi.fn() }],
    });
    const branding = TestBed.inject(BrandingService);
    branding.apply(new BrandingDto({ schoolName: 'Master', isMaster: true, accentColor: '#00a1ff', sidebarColor: undefined, logoVersion: undefined, faviconVersion: undefined }));

    const fixture = TestBed.createComponent(LoginPage);
    await fixture.whenStable();
    const element: HTMLElement = fixture.nativeElement;
    const backend = TestBed.inject(HttpTestingController);

    setValue(element, '#identifier', 'admin@demo.localhost');
    setValue(element, '#password', 'a long enough password');
    element.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
    backend.expectOne('/api/Users/login').flush(new Blob([JSON.stringify(true)], { type: 'application/json' }));

    await vi.waitFor(() => {
      for (const request of backend.match('/api/Users/me')) {
        request.flush(new Blob([JSON.stringify({ userName: 'admin@demo.localhost', roles: [] })], { type: 'application/json' }));
      }
      for (const request of backend.match('/api/Modules/enabled')) {
        request.flush(new Blob([JSON.stringify([])], { type: 'application/json' }));
      }
      for (const request of backend.match('/api/Users/me/rights')) {
        request.flush(new Blob([JSON.stringify({ modules: [] })], { type: 'application/json' }));
      }
      for (const request of backend.match('/api/Localization')) {
        request.flush(new Blob([JSON.stringify({ language: 'en', culture: 'en', languages: [] })], { type: 'application/json' }));
      }
      for (const request of backend.match('/api/Branding')) {
        request.flush(new Blob([JSON.stringify(schoolBranding)], { type: 'application/json' }));
      }
      expect(branding.schoolName()).toBe('Demo School');
    });

    expect(branding.isMaster()).toBe(false);
  });
});

describe('LoginPage trial banner and registration', () => {
  function setup() {
    TestBed.configureTestingModule({
      imports: [LoginPage],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), { provide: PAGE_RELOAD, useValue: vi.fn() }],
    });
    const fixture = TestBed.createComponent(LoginPage);
    return { fixture, http: TestBed.inject(HttpTestingController), element: fixture.nativeElement as HTMLElement };
  }

  const notice = (body: { isTrial: boolean; daysRemaining: number }) => new Blob([JSON.stringify(body)], { type: 'application/json' });

  it("shows the school's trial days above the form while it is on its trial", async () => {
    const { fixture, http, element } = setup();
    await fixture.whenStable();

    http.expectOne('/api/Subscriptions/trial-notice').flush(notice({ isTrial: true, daysRemaining: 42 }));

    await vi.waitFor(async () => {
      await fixture.whenStable();
      expect(element.querySelector('.mm-trial-banner')?.textContent).toContain('42');
    });
  });

  it('shows no banner when the school is not on a trial', async () => {
    const { fixture, http, element } = setup();
    await fixture.whenStable();

    http.expectOne('/api/Subscriptions/trial-notice').flush(notice({ isTrial: false, daysRemaining: 0 }));
    await fixture.whenStable();

    expect(element.querySelector('.mm-trial-banner')).toBeNull();
  });

  it('shows no banner when the notice cannot be read, and sign-in still works', async () => {
    const { fixture, http, element } = setup();
    await fixture.whenStable();

    http.expectOne('/api/Subscriptions/trial-notice').flush(null, { status: 500, statusText: 'Server Error' });
    await fixture.whenStable();

    expect(element.querySelector('.mm-trial-banner')).toBeNull();
    expect(element.querySelector('button[type="submit"]')).not.toBeNull();
  });

  it('sends the Register school button to the self-service registration', async () => {
    const { fixture } = setup();
    await fixture.whenStable();

    const link = (fixture.nativeElement as HTMLElement).querySelector<HTMLAnchorElement>('a.mm-auth-register')!;

    expect(link.getAttribute('href')).toBe('/register-school');
  });
});

describe('localReturnUrl', () => {
  it('keeps a path inside the app', () => {
    expect(localReturnUrl('/settings/branding')).toBe('/settings/branding');
  });

  it('refuses other sites', () => {
    expect(localReturnUrl('https://evil.example')).toBe('/');
    expect(localReturnUrl('//evil.example')).toBe('/');
    expect(localReturnUrl(null)).toBe('/');
  });
});

/** The branding the server returns for a school acting on the master address once it has signed in. */
const schoolBranding = { schoolName: 'Demo School', isMaster: false, accentColor: '#00a1ff', sidebarColor: undefined, logoVersion: undefined, faviconVersion: undefined };

function setValue(root: HTMLElement, selector: string, value: string): void {
  const input = root.querySelector<HTMLInputElement>(selector)!;
  input.value = value;
  input.dispatchEvent(new Event('input'));
}
