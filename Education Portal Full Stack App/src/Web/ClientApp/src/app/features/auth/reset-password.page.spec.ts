import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, provideRouter, Router } from '@angular/router';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { ResetPasswordPage } from './reset-password.page';

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

function setValue(element: HTMLElement, selector: string, value: string) {
  const input = element.querySelector<HTMLInputElement>(selector)!;
  input.value = value;
  input.dispatchEvent(new Event('input'));
}

function configure(fragment: string | null) {
  TestBed.configureTestingModule({
    imports: [ResetPasswordPage],
    providers: [
      provideRouter([]),
      provideHttpClient(),
      provideHttpClientTesting(),
      { provide: ActivatedRoute, useValue: { snapshot: { fragment } } },
    ],
  });
}

describe('ResetPasswordPage', () => {
  beforeEach(() => vi.restoreAllMocks());

  afterEach(() => TestBed.inject(HttpTestingController).verify());

  it('says the link is invalid when it has no account or token', async () => {
    configure(null);
    const fixture = TestBed.createComponent(ResetPasswordPage);
    await fixture.whenStable();

    expect(fixture.nativeElement.textContent).toContain('This reset link is invalid or has expired. Request a new one.');
    expect(fixture.nativeElement.querySelector('form')).toBeNull();
  });

  it('sends the account, token and new password from the link, then opens sign-in', async () => {
    configure('userId=u-1&token=abc%2Bdef');
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    const fixture = TestBed.createComponent(ResetPasswordPage);
    await fixture.whenStable();
    const element: HTMLElement = fixture.nativeElement;
    const http = TestBed.inject(HttpTestingController);

    setValue(element, '#newPassword', 'quiet orchard ladder 93');
    setValue(element, '#repeatPassword', 'quiet orchard ladder 93');
    element.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();

    const reset = http.expectOne('/api/Users/password-reset/complete');
    expect(JSON.parse(reset.request.body as string)).toEqual({
      userId: 'u-1',
      token: 'abc+def',
      newPassword: 'quiet orchard ladder 93',
    });
    reset.flush(null, { status: 204, statusText: 'No Content' });

    await vi.waitFor(() => expect(navigate).toHaveBeenCalledWith('/login'));
  });

  it('sends nothing when the new password is shorter than the policy minimum', async () => {
    configure('userId=u-1&token=abc');
    const fixture = TestBed.createComponent(ResetPasswordPage);
    await fixture.whenStable();
    const element: HTMLElement = fixture.nativeElement;

    setValue(element, '#newPassword', 'short-pass-141');
    setValue(element, '#repeatPassword', 'short-pass-141');
    element.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
    await fixture.whenStable();

    TestBed.inject(HttpTestingController).expectNone('/api/Users/password-reset/complete');
  });

  it('sends nothing when the two passwords differ', async () => {
    configure('userId=u-1&token=abc');
    const fixture = TestBed.createComponent(ResetPasswordPage);
    await fixture.whenStable();
    const element: HTMLElement = fixture.nativeElement;

    setValue(element, '#newPassword', 'quiet orchard ladder 93');
    setValue(element, '#repeatPassword', 'quiet orchard ladder 94');
    element.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
    await fixture.whenStable();

    expect(element.textContent).toContain('The new passwords do not match.');
    TestBed.inject(HttpTestingController).expectNone('/api/Users/password-reset/complete');
  });

  it("shows the server's message when the link has expired", async () => {
    configure('userId=u-1&token=old');
    const fixture = TestBed.createComponent(ResetPasswordPage);
    await fixture.whenStable();
    const element: HTMLElement = fixture.nativeElement;

    setValue(element, '#newPassword', 'quiet orchard ladder 93');
    setValue(element, '#repeatPassword', 'quiet orchard ladder 93');
    element.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
    TestBed.inject(HttpTestingController)
      .expectOne('/api/Users/password-reset/complete')
      .flush(blob({ status: 400, title: 'Bad Request', errors: { Token: ['This reset link is invalid or has expired. Request a new one.'] } }), {
        status: 400,
        statusText: 'Bad Request',
      });

    await vi.waitFor(async () => {
      await fixture.whenStable();
      expect(element.textContent).toContain('This reset link is invalid or has expired. Request a new one.');
    });
  });
});
