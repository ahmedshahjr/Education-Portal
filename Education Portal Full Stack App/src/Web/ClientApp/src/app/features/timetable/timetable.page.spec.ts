import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { describe, expect, it, vi } from 'vitest';
import { provideRights } from '../../shared/testing/form-test-helpers';
import { AccessRight, API_BASE_URL } from '../../web-api-client';
import { TimetablePage } from './timetable.page';

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const COURSE = '0190f3a0-0000-7000-8000-000000000001';
const SLOT = '0190f3a0-0000-7000-8000-000000000002';

async function render(slots?: unknown[], rights: readonly AccessRight[] = Object.values(AccessRight)) {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }, provideRouter([]), provideRights(...rights)],
  });
  const fixture = TestBed.createComponent(TimetablePage);
  const http = TestBed.inject(HttpTestingController);
  fixture.detectChanges();
  http.expectOne('/api/Campuses').flush(blob([]));
  http
    .expectOne((r) => r.url.startsWith('/api/TimetableSlots') && r.method === 'GET')
    .flush(
      blob(
        slots ?? [
          { id: SLOT, courseId: COURSE, courseName: 'Math', day: 'Tuesday', start: '09:00:00', end: '10:00:00', room: 'Room 2' },
          { id: 'other', courseId: COURSE, courseName: 'Math', day: 'Monday', start: '11:00:00', end: '12:00:00' },
        ]
      )
    );
  const element = fixture.nativeElement as HTMLElement;
  await vi.waitFor(async () => {
    await fixture.whenStable();
    fixture.detectChanges();
    expect(element.textContent).toMatch(slots ? /Sunday|Monday|Tuesday/ : /Room 2/);
  });
  return { element };
}

describe('TimetablePage', () => {
  it('lists the lessons from Monday on, with their times and rooms', async () => {
    const { element } = await render();

    const text = element.textContent ?? '';
    expect(text.indexOf('Monday')).toBeLessThan(text.indexOf('Tuesday'));
    expect(text).toContain('09:00 - 10:00');
    expect(text).toContain('Whole school');
  });

  it('opens the form page for a new lesson and for the row, which is named by its course and time', async () => {
    const { element } = await render();

    expect(element.querySelector('a[href="/timetable/lessons/new"]')!.textContent).toContain('Add lesson');
    expect(element.querySelector('a[aria-label="Edit Math, Tuesday 09:00 - 10:00"]')!.getAttribute('href')).toBe(`/timetable/lessons/${SLOT}/edit`);
  });

  it.each([
    ['Create', [AccessRight.View, AccessRight.Create], 1, 0],
    ['Edit', [AccessRight.View, AccessRight.Edit], 0, 2],
    ['View only', [AccessRight.View], 0, 0],
  ])('offers what the %s right allows', async (_, rights, add, edit) => {
    const { element } = await render(undefined, rights);

    expect(element.querySelectorAll('a[href="/timetable/lessons/new"]')).toHaveLength(add);
    expect(element.querySelectorAll('a[href$="/edit"]')).toHaveLength(edit);
  });

  it('orders the lessons by the school week, Sunday last, and by start time within a day', async () => {
    const lesson = (id: string, day: string, start: string) => ({ id, courseId: COURSE, courseName: 'Math', day, start, end: '23:00:00' });
    const { element } = await render([
      lesson('sun', 'Sunday', '08:00:00'),
      lesson('tue', 'Tuesday', '09:00:00'),
      lesson('mon-late', 'Monday', '11:00:00'),
      lesson('mon-early', 'Monday', '08:30:00'),
    ]);

    const text = element.textContent ?? '';
    const at = (day: string) => text.indexOf(day);
    expect(at('Monday')).toBeLessThan(at('Tuesday'));
    expect(at('Tuesday')).toBeLessThan(at('Sunday'));
    expect(text.indexOf('08:30')).toBeLessThan(text.indexOf('11:00'));
  });
});
