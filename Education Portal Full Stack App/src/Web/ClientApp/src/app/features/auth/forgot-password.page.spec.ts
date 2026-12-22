import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { ForgotPasswordPage } from './forgot-password.page';

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

function setValue(element: HTMLElement, selector: string, value: string) {
  const input = element.querySelector<HTMLInputElement>(selector)!;
  input.value = value;
  input.dispatchEvent(new Event('input'));
}

describe('ForgotPasswordPage', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [ForgotPasswordPage],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
  });

  afterEach(() => TestBed.inject(HttpTestingController).verify());

  it('sends the trimmed email and then confirms without saying whether an account matched', async () => {
    const fixture = TestBed.createComponent(ForgotPasswordPage);
    await fixture.whenStable();
    const element: HTMLElement = fixture.nativeElement;
    const http = TestBed.inject(HttpTestingController);

    setValue(element, '#identifier', '  ali@school1.local ');
    element.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();

    const request = http.expectOne('/api/Users/password-reset');
    expect(JSON.parse(request.request.body as string)).toEqual({ identifier: 'ali@school1.local' });
    request.flush(null, { status: 202, statusText: 'Accepted' });

    await fixture.whenStable();
    expect(element.textContent).toContain('If an account matches that email or phone number');
  });

  it('accepts an international phone number in the server format', async () => {
    const fixture = TestBed.createComponent(ForgotPasswordPage);
    await fixture.whenStable();
    const element: HTMLElement = fixture.nativeElement;
    const http = TestBed.inject(HttpTestingController);

    setValue(element, '#identifier', '+92 300 1234567');
    element.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();

    const request = http.expectOne('/api/Users/password-reset');
    expect(JSON.parse(request.request.body as string)).toEqual({ identifier: '+92 300 1234567' });
    request.flush(null, { status: 202, statusText: 'Accepted' });
  });

  it('sends nothing for a national number without its country code', async () => {
    const fixture = TestBed.createComponent(ForgotPasswordPage);
    await fixture.whenStable();
    const element: HTMLElement = fixture.nativeElement;
    const http = TestBed.inject(HttpTestingController);

    setValue(element, '#identifier', '0300 1234567');
    element.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
    await fixture.whenStable();

    http.expectNone('/api/Users/password-reset');
    expect(element.textContent).toContain('Enter an email address, or a phone number with its country code');
  });

  it('shows a retry message when the server is busy', async () => {
    const fixture = TestBed.createComponent(ForgotPasswordPage);
    await fixture.whenStable();
    const element: HTMLElement = fixture.nativeElement;

    setValue(element, '#identifier', 'ali@school1.local');
    element.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
    TestBed.inject(HttpTestingController)
      .expectOne('/api/Users/password-reset')
      .flush(null, { status: 429, statusText: 'Too Many Requests' });
    await fixture.whenStable();

    expect(element.textContent).toContain('Too many requests. Wait a minute and try again.');
  });
});
