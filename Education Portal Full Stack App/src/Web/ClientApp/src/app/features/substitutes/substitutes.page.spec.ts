import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { FormGroup } from '@angular/forms';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL } from '../../web-api-client';
import { SubstitutesPage } from './substitutes.page';
import { keyAfter } from './substitutes.logic';

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const LESSON = '0190f3a0-0000-7000-8000-000000000010';
const CAMPUS = '0190f3a0-0000-7000-8000-000000000011';
const ABSENT = '0190f3a0-0000-7000-8000-000000000012';
const CANDIDATE = '0190f3a0-0000-7000-8000-000000000013';
const ASSIGNMENT = '0190f3a0-0000-7000-8000-000000000014';

const uncovered = {
  slotId: LESSON,
  date: '2026-12-28',
  day: 'Monday',
  start: '09:00:00',
  end: '10:00:00',
  campusId: CAMPUS,
  courseName: 'Math',
  absentTeacherId: ABSENT,
  absentTeacherName: 'Asad Absent',
  status: 'Uncovered',
  assignmentId: undefined,
  substituteId: undefined,
  substituteName: undefined,
};

const cancelled = { ...uncovered, status: 'Cancelled', assignmentId: ASSIGNMENT, substituteId: CANDIDATE, substituteName: 'Hina Teacher' };

const covered = { ...uncovered, status: 'Covered', assignmentId: ASSIGNMENT, substituteId: CANDIDATE, substituteName: 'Hina Teacher' };

interface Host {
  form: FormGroup;
  reasonControl: { setValue(value: string): void; readonly invalid: boolean; readonly touched: boolean };
}

async function render(periods: unknown[]) {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
  });
  const fixture = TestBed.createComponent(SubstitutesPage);
  const http = TestBed.inject(HttpTestingController);
  fixture.detectChanges();
  http.expectOne('/api/Campuses').flush(blob([]));
  http.expectOne((r) => r.url === '/api/Substitutes/periods').flush(periods);
  const element = fixture.nativeElement as HTMLElement;
  await vi.waitFor(async () => {
    await fixture.whenStable();
    fixture.detectChanges();
    expect(element.textContent).toMatch(/Math|No lessons/);
  });
  return { fixture, http, element, page: fixture.componentInstance as unknown as Host };
}

function clickableLabels(element: HTMLElement): string[] {
  return [...element.querySelectorAll('button')].map((b) => b.textContent?.trim() ?? '');
}

function click(element: HTMLElement, fixture: { detectChanges(): void }, selector: string) {
  element.querySelector<HTMLButtonElement>(selector)!.click();
  fixture.detectChanges();
}

function clickLabelled(element: HTMLElement, fixture: { detectChanges(): void }, label: string) {
  [...element.querySelectorAll('button')].find((b) => b.textContent?.trim() === label)!.click();
  fixture.detectChanges();
}

/** jsdom does not submit a form from a submit button, so the form's submit event is sent directly. */
function submitCancelForm(element: HTMLElement, fixture: { detectChanges(): void }) {
  [...element.querySelectorAll('form')].at(-1)!.dispatchEvent(new Event('submit', { bubbles: true, cancelable: true }));
  fixture.detectChanges();
}

describe('SubstitutesPage', () => {
  it('lists a lesson of an absent teacher as uncovered', async () => {
    const { element } = await render([uncovered]);

    const text = element.textContent ?? '';
    expect(text).toContain('Asad Absent');
    expect(text).toContain('Math');
    expect(text).toContain('09:00 - 10:00');
    expect(text).toContain('Uncovered');
  });

  it('shows the campus and grade of each lesson', async () => {
    const { element } = await render([{ ...uncovered, campusName: 'North Campus', grade: 'Prep' }]);

    const text = element.textContent ?? '';
    expect(text).toContain('North Campus');
    expect(text).toContain('Prep');
  });

  it('keeps a cancelled substitution as history with no action', async () => {
    const { element } = await render([cancelled]);

    expect(element.textContent).toContain('Cancelled');
    expect(clickableLabels(element)).not.toContain('Cancel');
  });

  it('asks for the next seven days as calendar dates, uncovered only', async () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
    });
    const fixture = TestBed.createComponent(SubstitutesPage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(blob([]));

    const request = http.expectOne((r) => r.url === '/api/Substitutes/periods');
    expect(request.request.params.get('from')).toBe(keyAfter(0));
    expect(request.request.params.get('to')).toBe(keyAfter(7));
    expect(request.request.params.get('uncoveredOnly')).toBe('true');
    request.flush([]);
  });

  it('shows the range rule and sends nothing when the range is longer than 62 days', async () => {
    const { fixture, http, element, page } = await render([]);

    page.form.patchValue({ from: keyAfter(0), to: keyAfter(63) });
    fixture.detectChanges();

    expect(element.textContent).toContain('The range can be at most 62 days.');
    expect(element.querySelector<HTMLButtonElement>('button[type="submit"]')!.disabled).toBe(true);
    http.expectNone((r) => r.url === '/api/Substitutes/periods' && r.method === 'GET' && r.params.get('to') === keyAfter(63));
  });

  it('finds a free eligible teacher and assigns them for that date', async () => {
    const { fixture, http, element } = await render([uncovered]);

    click(element, fixture, 'button[aria-label="Find a substitute for this lesson"]');
    const candidates = http.expectOne((r) => r.url === '/api/Substitutes/candidates');
    expect(candidates.request.params.get('slotId')).toBe(LESSON);
    expect(candidates.request.params.get('date')).toBe('2026-12-28');
    candidates.flush([{ id: CANDIDATE, name: 'Hina Teacher', weeklyPeriods: 0 }]);
    fixture.detectChanges();
    expect(element.textContent).toContain('Hina Teacher');

    clickLabelled(element, fixture, 'Assign');
    const assign = http.expectOne((r) => r.url === '/api/Substitutes' && r.method === 'POST');
    expect(JSON.parse(assign.request.body as string)).toEqual({ slotId: LESSON, date: '2026-12-28', substituteId: CANDIDATE });
    assign.flush(blob(ASSIGNMENT));
    await vi.waitFor(() => http.expectOne((r) => r.url === '/api/Substitutes/periods').flush([covered]));
  });

  it('cancels a substitute only with a reason', async () => {
    const { fixture, http, element, page } = await render([covered]);

    click(element, fixture, 'button[aria-label="Cancel this substitute"]');
    submitCancelForm(element, fixture);
    http.expectNone((r) => r.method === 'POST');
    expect(page.reasonControl.invalid).toBe(true);
    expect(page.reasonControl.touched).toBe(true);

    page.reasonControl.setValue('Substitute fell ill.');
    fixture.detectChanges();
    submitCancelForm(element, fixture);
    const cancel = http.expectOne((r) => r.url === `/api/Substitutes/${ASSIGNMENT}/cancel` && r.method === 'POST');
    expect(JSON.parse(cancel.request.body as string)).toEqual(expect.objectContaining({ reason: 'Substitute fell ill.' }));
    cancel.flush(new Blob([]), { status: 204, statusText: 'No Content' });
    await vi.waitFor(() => http.expectOne((r) => r.url === '/api/Substitutes/periods').flush([uncovered]));
  });
});
