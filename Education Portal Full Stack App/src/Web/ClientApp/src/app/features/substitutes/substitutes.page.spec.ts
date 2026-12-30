import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { FormGroup } from '@angular/forms';
import { TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { describe, expect, it, vi } from 'vitest';
import { openedDialog, provideRights } from '../../shared/testing/form-test-helpers';
import { AccessRight, API_BASE_URL } from '../../web-api-client';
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
}

async function render(periods: unknown[], rights: readonly AccessRight[] = Object.values(AccessRight)) {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }, provideRights(...rights)],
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

function click(element: HTMLElement, fixture: { detectChanges(): void }, selector: string) {
  element.querySelector<HTMLButtonElement>(selector)!.click();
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
    expect(element.querySelector('.mm-crud-actions button')).toBeNull();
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

  const openForm = () => (TestBed.inject(MatDialog).openDialogs[0].componentInstance as { form: FormGroup }).form;

  it('finds a free eligible teacher and assigns them for that date', async () => {
    const { fixture, http, element } = await render([uncovered]);

    click(element, fixture, 'button[aria-label="Find a substitute for Math, 2026-12-28, 09:00 - 10:00"]');
    const dialog = await openedDialog('app-assign-substitute-dialog');
    http.expectOne((r) => r.url === '/api/Substitutes/candidates').flush([{ id: CANDIDATE, name: 'Hina Teacher', weeklyPeriods: 0 }]);
    openForm().setValue({ substituteId: CANDIDATE });
    dialog.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();

    http.expectOne((r) => r.url === '/api/Substitutes' && r.method === 'POST').flush(blob(ASSIGNMENT));
    await vi.waitFor(() => http.expectOne((r) => r.url === '/api/Substitutes/periods').flush([covered]));
  });

  it('cancels a substitute and reads the lessons again', async () => {
    const { fixture, http, element } = await render([covered]);

    click(element, fixture, 'button[aria-label="Cancel the substitute for Math, 2026-12-28, 09:00 - 10:00"]');
    const dialog = await openedDialog('app-cancel-substitute-dialog');
    openForm().setValue({ reason: 'Substitute fell ill.' });
    dialog.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();

    http.expectOne((r) => r.url === `/api/Substitutes/${ASSIGNMENT}/cancel`).flush(new Blob([]), { status: 204, statusText: 'No Content' });
    await vi.waitFor(() => http.expectOne((r) => r.url === '/api/Substitutes/periods').flush([uncovered]));
  });

  it.each([
    ['find', 'Create', uncovered],
    ['cancel', 'Edit', covered],
  ])('offers to %s a substitute only with the %s right', async (_, right, lesson) => {
    const without = await render([lesson], Object.values(AccessRight).filter((other) => other !== right));
    expect(without.element.querySelector('.mm-crud-actions button')).toBeNull();
    TestBed.resetTestingModule();

    const { element } = await render([lesson], [right as AccessRight]);
    expect(element.querySelector('.mm-crud-actions button')).not.toBeNull();
  });
});
