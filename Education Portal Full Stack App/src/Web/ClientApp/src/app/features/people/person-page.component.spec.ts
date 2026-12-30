import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting, TestRequest } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter, Router } from '@angular/router';
import { describe, expect, it, vi } from 'vitest';
import { AuthService } from '../../core/auth/auth.service';
import { ToastService } from '../../shared/services/toast.service';
import { API_BASE_URL, UserType } from '../../web-api-client';
import { PersonPageComponent } from './person-page.component';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });
const NEW_PERSON = '0190f3a0-0000-7000-8000-000000000022';

const tick = () => new Promise((resolve) => setTimeout(resolve, 0));

/**
 * Answers every request the page makes while it opens with an empty school (no students, roles or campuses). The page
 * makes its next requests only after the first ones answer, so this loops until nothing is waiting.
 */
async function answerStartUp(http: HttpTestingController, pack: unknown = null): Promise<void> {
  for (let round = 0; round < 10; round++) {
    await tick();
    const pending: TestRequest[] = http.match(() => true);
    if (pending.length === 0) {
      return;
    }
    for (const request of pending) {
      if (request.request.url.includes('/built-in')) {
        request.flush(null, { status: 204, statusText: 'No Content' });
      } else if (request.request.url.includes('/CountryPacks/current')) {
        // A school with no country pack answers 204 (EDP-27).
        if (pack === null) {
          request.flush(null, { status: 204, statusText: 'No Content' });
        } else {
          request.flush(json(pack));
        }
      } else {
        request.flush(json([]));
      }
    }
  }
}

async function render(pack: unknown = null) {
  TestBed.configureTestingModule({
    imports: [PersonPageComponent],
    providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([]), { provide: API_BASE_URL, useValue: '' }],
  });
  const fixture = TestBed.createComponent(PersonPageComponent);
  const http = TestBed.inject(HttpTestingController);
  fixture.detectChanges();
  await answerStartUp(http, pack);
  await vi.waitFor(() => {
    fixture.detectChanges();
    expect((fixture.componentInstance as unknown as PersonPageHost).loading()).toBe(false);
  });
  return { fixture, http, page: fixture.componentInstance as unknown as PersonPageHost };
}

interface PersonPageHost {
  loading(): boolean;
  hasUnsavedChanges(): boolean;
  form: { patchValue(value: Record<string, unknown>): void; invalid: boolean };
  selectedType(): UserType;
  showAdmissionNote(): boolean;
  save(): void;
}

describe('PersonPageComponent, adding a person', () => {
  it('says a student is completed in Admissions, and only a student', async () => {
    const { page } = await render();

    page.form.patchValue({ userType: UserType.Student });
    expect(page.showAdmissionNote()).toBe(true);
    page.form.patchValue({ userType: UserType.Teacher });
    expect(page.showAdmissionNote()).toBe(false);
  });

  it('adds a teacher with trimmed names, and leaves out a blank middle name and phone', async () => {
    const { page, http, fixture } = await render();
    const router = TestBed.inject(Router);
    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);

    page.form.patchValue({
      firstName: '  Ayesha ',
      middleName: '   ',
      lastName: ' Khan ',
      userType: UserType.Teacher,
      phone: '  ',
      email: 'ayesha@school.local',
      oneTimePassword: 'violet harbour lantern 47',
      roles: [],
      campuses: [],
      children: [],
    });
    expect(page.form.invalid).toBe(false);
    page.save();

    const request = http.expectOne({ method: 'POST', url: '/api/UserDetails' });
    const body = JSON.parse(request.request.body as string) as Record<string, unknown>;
    expect(body).toMatchObject({
      firstName: 'Ayesha',
      lastName: 'Khan',
      userType: UserType.Teacher,
      email: 'ayesha@school.local',
      oneTimePassword: 'violet harbour lantern 47',
    });
    expect(body).not.toHaveProperty('middleName');
    expect(body).not.toHaveProperty('phone');
    request.flush(json(NEW_PERSON));

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(navigate).toHaveBeenCalledWith(['/people']);
    });
  });

  it('does not send a person without a one-time password of at least 15 characters', async () => {
    const { page, http } = await render();

    page.form.patchValue({ firstName: 'Ayesha', lastName: 'Khan', userType: UserType.Teacher, email: 'ayesha@school.local', oneTimePassword: 'too short' });
    expect(page.form.invalid).toBe(true);
    page.save();

    http.expectNone({ method: 'POST', url: '/api/UserDetails' });
  });

  it('keeps a middle name and a phone number when they are given, trimmed', async () => {
    const { page, http } = await render();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    page.form.patchValue({
      firstName: 'Ayesha',
      middleName: ' Noor ',
      lastName: 'Khan',
      userType: UserType.Teacher,
      phone: ' +92 300 1234567 ',
      email: 'ayesha@school.local',
      oneTimePassword: 'violet harbour lantern 47',
    });
    page.save();

    const request = http.expectOne({ method: 'POST', url: '/api/UserDetails' });
    expect(JSON.parse(request.request.body as string)).toMatchObject({ middleName: 'Noor', phone: '+92 300 1234567' });
    request.flush(json(NEW_PERSON));
    await vi.waitFor(() => expect(navigate).toHaveBeenCalledWith(['/people']));
  });
});

describe('PersonPageComponent, the shared form page', () => {
  const typed = { firstName: 'Ayesha', lastName: 'Khan', userType: UserType.Teacher, email: 'ayesha@school.local', oneTimePassword: 'violet harbour lantern 47' };

  it.each([
    ['no first name', { firstName: '' }, 'This field is required.'],
    ['no last name', { lastName: '' }, 'This field is required.'],
    ['a phone number with letters', { phone: '12ab' }, 'Use digits with an optional leading +'],
    ['a wrong email', { email: 'ayesha' }, 'Enter a valid email address.'],
    ['a short one-time password', { oneTimePassword: 'too short' }, 'Use 15 to 128 characters.'],
  ])('sends nothing for %s and says why', async (_, wrong, message) => {
    const { page, http, fixture } = await render();
    page.form.patchValue({ ...typed, ...wrong });

    const root = fixture.nativeElement as HTMLElement;
    root.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
    fixture.detectChanges();

    http.expectNone({ method: 'POST', url: '/api/UserDetails' });
    expect(root.querySelector('mat-error')!.textContent).toContain(message);
    expect(root.querySelector('[role="status"]')!.textContent).toBe('Fields that need attention: 1');
  });

  it('shows why the server refused the save and keeps what was typed', async () => {
    const { page, http, fixture } = await render();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const root = fixture.nativeElement as HTMLElement;
    page.form.patchValue(typed);
    const lastName = root.querySelector<HTMLInputElement>('input[formcontrolname="lastName"]')!;
    lastName.value = 'Noor';
    lastName.dispatchEvent(new Event('input'));

    page.save();
    http.expectOne({ method: 'POST', url: '/api/UserDetails' })
      .flush(json({ errors: { Email: ['This email is already used.'] } }), { status: 400, statusText: 'Bad Request' });

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(root.querySelector('[role="alert"]')?.textContent).toContain('This email is already used.');
    });
    expect(lastName.value).toBe('Noor');
    expect(page.hasUnsavedChanges()).toBe(true);
    expect(navigate).not.toHaveBeenCalled();
  });
});

describe('PersonPageComponent, changing a person', () => {
  const EXISTING = '0190f3a0-0000-7000-8000-000000000023';

  it('saves the changes without a login: no email or one-time password is sent', async () => {
    TestBed.configureTestingModule({
      imports: [PersonPageComponent],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        { provide: API_BASE_URL, useValue: '' },
        { provide: ActivatedRoute, useValue: { snapshot: { paramMap: convertToParamMap({ id: EXISTING }) } } },
      ],
    });
    const fixture = TestBed.createComponent(PersonPageComponent);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();

    const existing = { id: EXISTING, firstName: 'Ayesha', lastName: 'Khan', userType: UserType.Teacher, email: 'ayesha@school.local' };
    // The form loads in a chain of requests, and each answer starts the next one, so answer whatever is pending until the page is ready.
    await vi.waitFor(() => {
      for (const request of http.match(() => true)) {
        if (request.request.url.includes('/built-in')) {
          request.flush(null, { status: 204, statusText: 'No Content' });
        } else if (request.request.url === '/api/UserDetails' || request.request.url === '/api/UserDetails?') {
          request.flush(json([existing]));
        } else {
          request.flush(json([]));
        }
      }
      expect((fixture.componentInstance as unknown as PersonPageHost).loading()).toBe(false);
    });

    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const page = fixture.componentInstance as unknown as PersonPageHost;
    page.form.patchValue({ firstName: ' Ayesha ', middleName: '', lastName: 'Khan', userType: UserType.Teacher });
    page.save();

    const request = http.expectOne({ method: 'PUT', url: `/api/UserDetails/${EXISTING}` });
    const body = JSON.parse(request.request.body as string) as Record<string, unknown>;
    expect(body).toMatchObject({ firstName: 'Ayesha', lastName: 'Khan' });
    expect(body).not.toHaveProperty('email');
    expect(body).not.toHaveProperty('oneTimePassword');
    request.flush(null, { status: 204, statusText: 'No Content' });
    await vi.waitFor(() => expect(navigate).toHaveBeenCalledWith(['/people']));
  });
});

describe('PersonPageComponent, identity document of a Pakistani school', () => {
  const pakistan = { code: 'PK', name: 'Pakistan', version: 1, identityDocuments: ['Cnic'] };

  it('sends the CNIC and its number, trimmed, when a person is added', async () => {
    const { page, http, fixture } = await render(pakistan);
    const router = TestBed.inject(Router);
    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);
    vi.spyOn(TestBed.inject(ToastService), 'success').mockImplementation(() => undefined);

    page.form.patchValue({
      firstName: 'Ayesha',
      lastName: 'Khan',
      userType: UserType.Teacher,
      email: 'ayesha@school.local',
      oneTimePassword: 'a-one-time-password-2026',
      identityDocument: 'Cnic',
      identityNumber: '  35202-1234567-1  ',
    });
    fixture.detectChanges();
    page.save();

    const request = http.expectOne('/api/UserDetails');
    expect(JSON.parse(request.request.body as string)).toMatchObject({ identityDocument: 'Cnic', identityNumber: '35202-1234567-1' });
    request.flush(json(NEW_PERSON));
    await vi.waitFor(() => expect(navigate).toHaveBeenCalledWith(['/people']));
  });

  it('refuses a CNIC in the wrong format and sends nothing', async () => {
    const { page, http, fixture } = await render(pakistan);

    page.form.patchValue({
      firstName: 'Ayesha',
      lastName: 'Khan',
      userType: UserType.Teacher,
      email: 'ayesha@school.local',
      oneTimePassword: 'a-one-time-password-2026',
      identityDocument: 'Cnic',
      identityNumber: '3520212345671',
    });
    fixture.detectChanges();
    page.save();
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('The number is not in the format of this document.');
    http.expectNone('/api/UserDetails');
  });
});

describe('PersonPageComponent, verified identity number (EDP-27)', () => {
  const STAFF_PERSON = '0190f3a0-0000-7000-8000-000000000031';
  const STUDENT_PERSON = '0190f3a0-0000-7000-8000-000000000032';
  const CNIC_NUMBER = '35202-1234567-1';
  const pakistan = { code: 'PK', name: 'Pakistan', version: 1, identityDocuments: ['Cnic'] };

  /** The signed-in account: an administrator or not, the rights it holds, and whether it is the Principal. */
  interface Account {
    administrator: boolean;
    rights: { modules: { module: string; rights: { right: string; allCampuses: boolean; campusIds: string[] }[] }[]; isPrincipal: boolean };
  }

  const editing = (module: string): Account['rights']['modules'] => [{ module, rights: [{ right: 'Edit', allCampuses: true, campusIds: [] }] }];

  /** Opens the page for one person, with the account's rights and the school's country pack, answering each request. */
  async function renderPerson(person: Record<string, unknown>, account: Account) {
    TestBed.configureTestingModule({
      imports: [PersonPageComponent],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        { provide: API_BASE_URL, useValue: '' },
        { provide: ActivatedRoute, useValue: { snapshot: { paramMap: convertToParamMap({ id: person['id'] }) } } },
      ],
    });
    const fixture = TestBed.createComponent(PersonPageComponent);
    const http = TestBed.inject(HttpTestingController);
    TestBed.inject(AuthService).initialize().subscribe();
    fixture.detectChanges();

    const page = fixture.componentInstance as unknown as PersonPageHost;
    await vi.waitFor(() => {
      for (const request of http.match(() => true)) {
        const url = request.request.url;
        if (url === '/api/Users/me') {
          request.flush(json({ id: 'user-1', userName: 'staff', roles: account.administrator ? ['Administrator'] : [], mustChangePassword: false }));
        } else if (url === '/api/Users/me/rights') {
          request.flush(json({ ...account.rights, modules: account.rights.modules, isParent: false }));
        } else if (url.includes('/built-in')) {
          request.flush(null, { status: 204, statusText: 'No Content' });
        } else if (url.includes('/CountryPacks/current')) {
          request.flush(json(pakistan));
        } else if (url === '/api/UserDetails' || url === '/api/UserDetails?') {
          request.flush(json([person]));
        } else {
          request.flush(json([]));
        }
      }
      fixture.detectChanges();
      expect(page.loading()).toBe(false);
    });
    return { fixture, http, page, root: fixture.nativeElement as HTMLElement };
  }

  const buttonWithText = (root: HTMLElement, text: string) =>
    Array.from(root.querySelectorAll('button')).find((button) => button.textContent?.includes(text));

  const control = (root: HTMLElement, name: string) => root.querySelector<HTMLInputElement>(`input[formcontrolname="${name}"]`);

  it('shows Verified and no verify action once the number is verified', async () => {
    const { root } = await renderPerson(
      { id: STAFF_PERSON, firstName: 'Ayesha', lastName: 'Khan', userType: UserType.Teacher, identityNumberMasked: '***********67-1', identityVerifiedAt: '2026-12-20T10:00:00Z' },
      { administrator: false, rights: { modules: editing('Staff'), isPrincipal: false } }
    );

    expect(root.textContent).toContain('Verified');
    expect(buttonWithText(root, 'Verify number')).toBeUndefined();
  });

  it('verifies an unverified number when the account has Edit in Staff, and then shows it verified', async () => {
    const { fixture, http, root } = await renderPerson(
      { id: STAFF_PERSON, firstName: 'Ayesha', lastName: 'Khan', userType: UserType.Teacher, identityNumberMasked: '***********67-1' },
      { administrator: false, rights: { modules: editing('Staff'), isPrincipal: false } }
    );

    // The confirmation toast is not under test here, so it is not shown.
    const toast = vi.spyOn(TestBed.inject(ToastService), 'success').mockImplementation(() => undefined);
    buttonWithText(root, 'Verify number')?.click();
    http.expectOne({ method: 'POST', url: `/api/UserDetails/${STAFF_PERSON}/identity-number/verify` }).flush(null, { status: 204, statusText: 'No Content' });
    fixture.detectChanges();

    expect(root.textContent).toContain('Verified');
    expect(buttonWithText(root, 'Verify number')).toBeUndefined();
    expect(toast).toHaveBeenCalledWith('Identity number verified.');
  });

  it('offers no verify action to an account without Edit in Staff', async () => {
    const { root } = await renderPerson(
      { id: STAFF_PERSON, firstName: 'Ayesha', lastName: 'Khan', userType: UserType.Teacher, identityNumberMasked: '***********67-1' },
      { administrator: false, rights: { modules: [], isPrincipal: false } }
    );

    expect(buttonWithText(root, 'Verify number')).toBeUndefined();
  });

  it('a student is verified with the Students right, so a Staff-only account has no verify action for a student', async () => {
    const { root } = await renderPerson(
      { id: STUDENT_PERSON, firstName: 'Ali', lastName: 'Khan', userType: UserType.Student, identityNumberMasked: '***********67-1' },
      { administrator: false, rights: { modules: editing('Staff'), isPrincipal: false } }
    );

    expect(buttonWithText(root, 'Verify number')).toBeUndefined();
  });

  it('locks a verified number for an account that is neither an administrator nor the Principal', async () => {
    const { root } = await renderPerson(
      { id: STAFF_PERSON, firstName: 'Ayesha', lastName: 'Khan', userType: UserType.Teacher, identityDocument: 'Cnic', identityNumberMasked: '***********67-1', identityVerifiedAt: '2026-12-20T10:00:00Z' },
      { administrator: false, rights: { modules: editing('Staff'), isPrincipal: false } }
    );

    expect(control(root, 'identityNumber')?.disabled).toBe(true);
    expect(control(root, 'identityOverrideReason')).toBeNull();
    expect(root.textContent).toContain('Only an administrator or the Principal can change it.');
  });

  it('an administrator changes a verified number only with a reason, and the reason is sent', async () => {
    const { fixture, http, page } = await renderPerson(
      { id: STAFF_PERSON, firstName: 'Ayesha', lastName: 'Khan', userType: UserType.Teacher, identityDocument: 'Cnic', identityNumberMasked: '***********67-1', identityVerifiedAt: '2026-12-20T10:00:00Z' },
      { administrator: true, rights: { modules: [], isPrincipal: false } }
    );
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    page.form.patchValue({ identityDocument: 'Cnic', identityNumber: '35202-7654321-9' });
    fixture.detectChanges();
    expect(page.form.invalid).toBe(true);
    page.save();
    http.expectNone({ method: 'PUT', url: `/api/UserDetails/${STAFF_PERSON}` });

    page.form.patchValue({ identityOverrideReason: '  Typing error on the form  ' });
    fixture.detectChanges();
    expect(page.form.invalid).toBe(false);
    page.save();

    const request = http.expectOne({ method: 'PUT', url: `/api/UserDetails/${STAFF_PERSON}` });
    expect(JSON.parse(request.request.body as string)).toMatchObject({
      identityDocument: 'Cnic',
      identityNumber: '35202-7654321-9',
      identityOverrideReason: 'Typing error on the form',
    });
    request.flush(null, { status: 204, statusText: 'No Content' });
    await vi.waitFor(() => expect(navigate).toHaveBeenCalledWith(['/people']));
  });

  it('the Principal may change a verified number with a reason, and sees the reason field', async () => {
    const { fixture, http, page, root } = await renderPerson(
      { id: STAFF_PERSON, firstName: 'Ayesha', lastName: 'Khan', userType: UserType.Teacher, identityDocument: 'Cnic', identityNumberMasked: '***********67-1', identityVerifiedAt: '2026-12-20T10:00:00Z' },
      { administrator: false, rights: { modules: editing('Staff'), isPrincipal: true } }
    );

    expect(control(root, 'identityOverrideReason')).not.toBeNull();
    page.form.patchValue({ identityDocument: 'Cnic', identityNumber: CNIC_NUMBER });
    fixture.detectChanges();
    expect(page.form.invalid).toBe(true);
    // Save marks the form touched, so the reason's error shows, as it does for the user.
    page.save();
    fixture.detectChanges();
    expect(root.textContent).toContain('Give the reason for changing a verified number.');
    http.expectNone({ method: 'PUT', url: `/api/UserDetails/${STAFF_PERSON}` });
  });

  it('a verified number that is not changed needs no reason', async () => {
    const { fixture, page } = await renderPerson(
      { id: STAFF_PERSON, firstName: 'Ayesha', lastName: 'Khan', userType: UserType.Teacher, identityDocument: 'Cnic', identityNumberMasked: '***********67-1', identityVerifiedAt: '2026-12-20T10:00:00Z' },
      { administrator: true, rights: { modules: [], isPrincipal: false } }
    );

    page.form.patchValue({ lastName: 'Changed' });
    fixture.detectChanges();
    expect(page.form.invalid).toBe(false);
  });
});
