import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideNativeDateAdapter } from '@angular/material/core';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { answerQuestion, provideRights } from '../../shared/testing/form-test-helpers';
import { AccessRight } from '../../web-api-client';
import { SchoolCalendarPanelComponent } from './school-calendar-panel.component';

const today = new Date();
const pad = (n: number) => String(n).padStart(2, '0');
const day = (d: number) => `${today.getFullYear()}-${pad(today.getMonth() + 1)}-${pad(d)}`;

async function render(rights: readonly AccessRight[] = Object.values(AccessRight), query: Record<string, string> = {}) {
  TestBed.configureTestingModule({
    imports: [SchoolCalendarPanelComponent],
    providers: [provideHttpClient(), provideHttpClientTesting(), provideNativeDateAdapter(), provideRouter([]), provideRights(...rights),
      { provide: ActivatedRoute, useValue: { snapshot: { queryParamMap: convertToParamMap(query) } } }],
  });
  const http = TestBed.inject(HttpTestingController);
  const fixture = TestBed.createComponent(SchoolCalendarPanelComponent);
  fixture.componentRef.setInput('campuses', [{ id: 'campus-1', name: 'North' }]);
  fixture.detectChanges();
  await fixture.whenStable();
  const request = http.expectOne((r) => r.url === '/api/SchoolCalendar');
  request.flush({
    holidays: [{ id: 'h1', campusId: undefined, title: 'Spring break', startDate: day(1), endDate: day(3), type: 'Vacation', appliesTo: 'Both', isTentative: false }],
    events: [{ id: 'e1', campusId: 'campus-1', title: 'Sports day', eventDate: day(2), startTime: '09:00:00', endTime: '12:00:00', type: 'Sports', audience: 'All' }],
    schoolEvents: [],
  });
  await vi.waitFor(() => {
    fixture.detectChanges();
    expect(fixture.componentInstance.entries()).not.toBeNull();
  });
  return { fixture, http, asked: request.request.params, element: fixture.nativeElement as HTMLElement };
}

describe('SchoolCalendarPanelComponent', () => {
  beforeEach(() => TestBed.resetTestingModule());
  afterEach(() => TestBed.inject(HttpTestingController).verify());

  it('lists the month and marks what happens on the chosen day', async () => {
    const { fixture, element } = await render();
    const panel = fixture.componentInstance;

    expect(element.textContent).toContain('Spring break');
    expect(element.textContent).toContain('09:00 – 12:00');
    panel.selectDay(new Date(today.getFullYear(), today.getMonth(), 2));
    expect(panel.dayEntries().map((e) => e.title)).toEqual(['Spring break', 'Sports day']);
    panel.selectDay(new Date(today.getFullYear(), today.getMonth(), 4));
    expect(panel.dayEntries()).toEqual([]);
  });

  it('lists a school event as read-only and asks for school events, or leaves them out on request', async () => {
    const { fixture, http, element } = await render();
    const panel = fixture.componentInstance;
    const sports = new Date(today.getFullYear(), today.getMonth(), 6, 9, 0);
    const sportsEnd = new Date(today.getFullYear(), today.getMonth(), 6, 13, 0);

    // A school event arrives with the next answer: it is listed, but it has no edit or delete button.
    panel.reload();
    const [withSchool] = http.match((r) => r.urlWithParams.includes('includeSchoolEvents=true'));
    withSchool.flush({
      holidays: [],
      events: [],
      schoolEvents: [{ id: 's1', title: 'Founders fair', description: undefined, startsAt: sports.toISOString(), endsAt: sportsEnd.toISOString(), audience: 'All' }],
    });
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Founders fair');
    });
    expect(panel.entries()?.find((e) => e.title === 'Founders fair')?.kind).toBe('school');
    expect(element.querySelector('[aria-label="Edit Founders fair"]')).toBeNull();
    expect(element.querySelector('[aria-label="Delete Founders fair"]')).toBeNull();

    // The toggle reloads without the school events.
    panel.setShowSchoolEvents(false);
    TestBed.flushEffects();
    const [withoutSchool] = http.match((r) => r.urlWithParams.includes('includeSchoolEvents=false'));
    withoutSchool.flush({ holidays: [], events: [], schoolEvents: [] });
    await vi.waitFor(() => expect(panel.entries()?.some((e) => e.kind === 'school')).toBe(false));
  });

  it('opens the add pages on the chosen day and campus, and the edit page on the day of the entry', async () => {
    const { fixture, element } = await render();
    fixture.componentInstance.selectDay(new Date(today.getFullYear(), today.getMonth(), 5));
    fixture.detectChanges();
    const link = (text: string) => [...element.querySelectorAll('a')].find((a) => a.textContent?.trim() === text)?.getAttribute('href');

    expect(link('Add holiday')).toBe(`/academic-calendar/holidays/new?day=${day(5)}`);
    expect(link('Add event')).toBe(`/academic-calendar/events/new?day=${day(5)}`);
    expect(element.querySelector('a[aria-label="Edit Spring break"]')!.getAttribute('href')).toBe(`/academic-calendar/holidays/h1/edit?day=${day(1)}`);
    expect(element.querySelector('a[aria-label="Edit Sports day"]')!.getAttribute('href')).toBe(`/academic-calendar/events/e1/edit?day=${day(2)}`);
  });

  it('opens on the day and the campus the way back from a form asks for', async () => {
    const { fixture, asked } = await render(undefined, { day: day(2), campusId: 'campus-1' });

    expect(asked.get('campusId')).toBe('campus-1');
    expect(fixture.componentInstance.dayEntries().map((e) => e.title)).toEqual(['Spring break', 'Sports day']);
  });

  it('opens on today when the address holds no real day', async () => {
    const { fixture } = await render(undefined, { day: '2026-02-31' });

    expect(fixture.componentInstance.selectedDay().toDateString()).toBe(today.toDateString());
  });

  it('deletes a holiday only after the question that names it', async () => {
    const { http, element } = await render();

    element.querySelector<HTMLButtonElement>('button[aria-label="Delete Spring break"]')!.click();
    await answerQuestion('Spring break', 'Delete');

    http.expectOne({ method: 'DELETE', url: '/api/SchoolCalendar/holidays/h1' }).flush(null);
    await vi.waitFor(() => http.expectOne((r) => r.url === '/api/SchoolCalendar').flush({ holidays: [], events: [], schoolEvents: [] }));
  });

  it('shows no add, edit or delete button to a user who may only view', async () => {
    const { element } = await render([AccessRight.View]);

    expect(element.textContent).toContain('Spring break');
    expect(element.textContent).not.toContain('Add holiday');
    expect(element.querySelector('.mm-crud-actions :is(a, button)')).toBeNull();
  });
});
