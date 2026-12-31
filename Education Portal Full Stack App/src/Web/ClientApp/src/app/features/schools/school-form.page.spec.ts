import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { API_BASE_URL } from '../../web-api-client';
import { SchoolFormPage } from './school-form.page';

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });
const countries = { items: [{ id: '0190f3a0-0000-7000-8000-000000000001', code: 'PK', name: 'Pakistan', languages: ['en', 'ur'] }], pageNumber: 1, totalPages: 1, totalCount: 1 };

function create() {
  TestBed.configureTestingModule({
    providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
  });
  const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
  const fixture = TestBed.createComponent(SchoolFormPage);
  const http = TestBed.inject(HttpTestingController);
  http.expectOne((r) => r.url.startsWith('/api/Countries?')).flush(blob(countries));
  const element = fixture.nativeElement as HTMLElement;
  /** What the page has sent since the last call. */
  const sent = () => http.match((r) => r.method === 'POST' && r.url === '/api/Schools').map((r) => ({ request: r, body: JSON.parse(r.request.body as string) }));
  const submit = () => {
    element.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
    fixture.detectChanges();
  };
  return { fixture, http, element, navigate, sent, submit };
}

function fill(element: HTMLElement, name: string, value: string) {
  const input = element.querySelector<HTMLInputElement>(`input[formcontrolname="${name}"]`)!;
  input.value = value;
  input.dispatchEvent(new Event('input'));
}

describe('SchoolFormPage', () => {
  afterEach(() => TestBed.inject(HttpTestingController).verify());

  it('sends a new school with its first administrator, domain in lower case', async () => {
    const { fixture, sent, element, submit, navigate } = create();
    await fixture.whenStable();

    fill(element, 'name', '  New School ');
    fill(element, 'domain', 'New-School.Localhost');
    fill(element, 'administratorEmail', ' head@new-school.local ');
    fill(element, 'administratorPassword', 'violet harbour lantern 47');
    submit();

    const [{ request, body }] = sent();
    expect(body).toEqual({
      name: 'New School',
      domain: 'new-school.localhost',
      administratorEmail: 'head@new-school.local',
      administratorPassword: 'violet harbour lantern 47',
    });
    request.flush(blob('0190f3a0-0000-7000-8000-000000000009'), { status: 201, statusText: 'Created' });
    await vi.waitFor(() => expect(navigate).toHaveBeenCalledWith(['/schools']));
    expect(fixture.componentInstance.hasUnsavedChanges()).toBe(false);
  });

  it('sends nothing until the required fields are filled', async () => {
    const { fixture, sent, element, submit } = create();
    await fixture.whenStable();

    submit();

    expect(sent()).toEqual([]);
    const errors = [...element.querySelectorAll('mat-error')].map((e) => e.textContent?.trim());
    expect(errors).toEqual(["Enter the school's name.", 'Enter a host name such as school1.com, without http:// or a path.', 'Enter a valid email address.', 'Use 15 to 128 characters.']);
  });

  it.each(['https://school.com', 'school.com:8080', 'school.com/path', '-school.com', 'school..com'])(
    'refuses %s as a domain',
    async (domain) => {
      const { fixture, sent, element, submit } = create();
      await fixture.whenStable();

      fill(element, 'name', 'New School');
      fill(element, 'domain', domain);
      fill(element, 'administratorEmail', 'head@new-school.local');
      fill(element, 'administratorPassword', 'violet harbour lantern 47');
      submit();

      expect(sent()).toEqual([]);
    }
  );

  it('refuses a one-time password shorter than 15 characters', async () => {
    const { fixture, sent, element, submit } = create();
    await fixture.whenStable();

    fill(element, 'name', 'New School');
    fill(element, 'domain', 'new.localhost');
    fill(element, 'administratorEmail', 'head@new-school.local');
    fill(element, 'administratorPassword', 'too-short');
    submit();

    expect(sent()).toEqual([]);
  });

  it('generates a random one-time password long enough for the policy', async () => {
    const { fixture, element } = create();
    await fixture.whenStable();

    const generate = [...element.querySelectorAll<HTMLButtonElement>('button')].find((b) => b.textContent?.includes('Generate'))!;
    generate.click();
    const first = element.querySelector<HTMLInputElement>('input[formcontrolname="administratorPassword"]')!.value;
    generate.click();
    const second = element.querySelector<HTMLInputElement>('input[formcontrolname="administratorPassword"]')!.value;

    expect(first.length).toBeGreaterThanOrEqual(15);
    expect(second).not.toBe(first);
  });

  it('accepts a domain label of exactly 63 characters and refuses one of 64', async () => {
    const { fixture, sent, element, submit } = create();
    await fixture.whenStable();

    fill(element, 'name', 'New School');
    fill(element, 'administratorEmail', 'head@new-school.local');
    fill(element, 'administratorPassword', 'violet harbour lantern 47');

    fill(element, 'domain', 'a'.repeat(63) + '.com');
    submit();
    const [accepted] = sent();
    expect(accepted.body.domain).toBe('a'.repeat(63) + '.com');
    accepted.request.flush(blob({}), { status: 500, statusText: 'Server Error' });
    await vi.waitFor(() => expect(fixture.componentInstance['busy']()).toBe(false));

    fill(element, 'domain', 'a'.repeat(64) + '.com');
    submit();
    expect(sent()).toEqual([]);
  });

  it.each(['under_score.com', 'has space.com', 'a..b.com'])('refuses %s, a name the server would not accept', async (domain) => {
    const { fixture, sent, element, submit } = create();
    await fixture.whenStable();

    fill(element, 'name', 'New School');
    fill(element, 'domain', domain);
    fill(element, 'administratorEmail', 'head@new-school.local');
    fill(element, 'administratorPassword', 'violet harbour lantern 47');
    submit();

    expect(sent()).toEqual([]);
    expect(element.textContent).toContain('Enter a host name such as school1.com');
  });

  it("shows the server's message and keeps what was typed when the school is refused", async () => {
    const { fixture, sent, element, submit, navigate } = create();
    await fixture.whenStable();
    fill(element, 'name', 'Copy');
    fill(element, 'domain', 'alphaacademy.localhost');
    fill(element, 'administratorEmail', 'head@new.local');
    fill(element, 'administratorPassword', 'violet harbour lantern 47');
    submit();

    sent()[0].request.flush(blob({ status: 400, title: 'Bad Request', errors: { Domain: ['Another school already uses this domain.'] } }), { status: 400, statusText: 'Bad Request' });

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.querySelector('[role="alert"]')?.textContent).toContain('Another school already uses this domain.');
    });
    expect(element.querySelector<HTMLInputElement>('input[formcontrolname="name"]')!.value).toBe('Copy');
    expect(fixture.componentInstance.hasUnsavedChanges()).toBe(true);
    expect(navigate).not.toHaveBeenCalled();
  });
});
