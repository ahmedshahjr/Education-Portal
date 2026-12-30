import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { closeDialogs } from '../../../shared/testing/confirm-question';
import { json, until } from '../../../shared/testing/http-test-helpers';
import { openedDialog, renderDialog, typeInto } from '../../../shared/testing/render-dialog';
import { API_BASE_URL } from '../../../web-api-client';
import { StudentLoginComponent } from './student-login.component';
import { StudentLoginDialog } from './student-login.dialog';

const URL = '/api/UserDetails/stu-1/login';
const PASSWORD = 'x'.repeat(15);

afterEach(closeDialogs);

describe('StudentLoginComponent', () => {
  it('opens the form in a dialog and says the login is created', async () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
    });
    const fixture = TestBed.createComponent(StudentLoginComponent);
    fixture.componentRef.setInput('studentId', 'stu-1');
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;
    expect(element.querySelector('form')).toBeNull();

    element.querySelector('button')!.click();
    const dialog = await openedDialog('app-student-login-dialog');
    typeInto(dialog, 'email', 'ali@school.test');
    typeInto(dialog, 'oneTimePassword', PASSWORD);
    dialog.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
    TestBed.inject(HttpTestingController).expectOne(URL).flush(new Blob(), { status: 204, statusText: 'No Content' });

    await until(fixture, () => expect(element.querySelector('[role="status"]')?.textContent).toContain('Login created'));
  });
});

describe('StudentLoginDialog', () => {
  const render = () => renderDialog(StudentLoginDialog, { studentId: 'stu-1' });

  it.each([
    ['no email', '', PASSWORD, 'Enter a valid email address.'],
    ['a wrong email', 'ali', PASSWORD, 'Enter a valid email address.'],
    ['a password of 14 characters', 'ali@school.test', 'x'.repeat(14), 'Use at least 15 characters.'],
  ])('sends nothing for %s', (_case, email, password, message) => {
    const { element, http, type, submit } = render();

    type('email', email);
    type('oneTimePassword', password);
    submit();

    expect(element.textContent).toContain(message);
    http.expectNone(URL);
  });

  it('sends the email and the password of the student, then closes', async () => {
    const { http, close, type, submit } = render();

    type('email', 'ali@school.test');
    type('oneTimePassword', PASSWORD);
    submit();

    const request = http.expectOne({ method: 'POST', url: URL });
    expect(JSON.parse(request.request.body as string)).toEqual({ personId: 'stu-1', email: 'ali@school.test', oneTimePassword: PASSWORD });
    request.flush(new Blob(), { status: 204, statusText: 'No Content' });
    await vi.waitFor(() => expect(close).toHaveBeenCalledWith(true));
  });

  it('shows the server message and keeps the email', async () => {
    const { fixture, element, http, close, type, submit } = render();

    type('email', 'ali@school.test');
    type('oneTimePassword', PASSWORD);
    submit();
    http.expectOne(URL).flush(json({ errors: { email: ['This email is already used.'] } }), { status: 400, statusText: 'Bad Request' });

    await until(fixture, () => expect(element.textContent).toContain('This email is already used.'));
    expect(fixture.componentInstance['form'].controls.email.value).toBe('ali@school.test');
    expect(close).not.toHaveBeenCalled();
  });
});
