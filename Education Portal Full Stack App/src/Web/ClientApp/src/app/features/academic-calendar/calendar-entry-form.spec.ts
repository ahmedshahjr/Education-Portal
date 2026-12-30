import { Type } from '@angular/core';
import { describe, expect, it, vi } from 'vitest';
import { answerQuestion, renderFormPage } from '../../shared/testing/form-test-helpers';
import { json } from '../../shared/testing/http-test-helpers';
import { AccessRight } from '../../web-api-client';
import { CalendarEventFormPage } from './calendar-event-form.page';
import { HolidayFormPage } from './holiday-form.page';

const CAMPUS = '0190f3a0-0000-7000-8000-000000000003';
const NOTHING = { holidays: [] as unknown[], events: [] as unknown[], schoolEvents: [] as unknown[] };

const holiday = { id: 'h1', campusId: CAMPUS, title: 'Spring break', startDate: '2027-03-01', endDate: '2027-03-05', type: 'Vacation', appliesTo: 'Both', isTentative: true };
const event = { id: 'e1', campusId: CAMPUS, title: 'Sports day', description: 'On the field', eventDate: '2027-03-02', startTime: '09:00:00', endTime: '12:00:00', type: 'Sports', audience: 'All' };

const kinds = [
  { name: 'holiday', page: HolidayFormPage as Type<unknown>, entry: holiday, month: { ...NOTHING, holidays: [holiday] }, url: '/api/SchoolCalendar/holidays/h1' },
  { name: 'event', page: CalendarEventFormPage as Type<unknown>, entry: event, month: { ...NOTHING, events: [event] }, url: '/api/SchoolCalendar/events/e1' },
];

/** What the holiday page and the event page do the same way when they open a saved entry. */
describe.each(kinds)('Editing a calendar $name', ({ page: component, entry, month, url }) => {
  function edit(rights?: readonly AccessRight[], answer: object = month) {
    const page = renderFormPage(component, { params: { entryId: entry.id }, query: { day: '2027-03-02' } }, rights);
    page.http.expectOne('/api/Campuses').flush(json([{ id: CAMPUS, name: 'North' }]));
    const request = page.http.expectOne((r) => r.url === '/api/SchoolCalendar');
    expect(request.request.params.get('from')).toBe('2027-03-01');
    expect(request.request.params.get('to')).toBe('2027-03-31');
    request.flush(answer);
    page.fixture.detectChanges();
    return page;
  }

  it('opens with the saved values, shows why the server refused the save and keeps what was typed', async () => {
    const { fixture, http, form, submit, messages, navigate } = edit();
    form.patchValue({ title: 'Renamed' });

    submit();

    const put = http.expectOne({ method: 'PUT', url });
    const { id: _id, ...saved } = entry;
    expect(JSON.parse(put.request.body as string)).toEqual({ ...saved, title: 'Renamed' });
    put.flush(json({ errors: { Title: ['The day is taken.'] } }), { status: 400, statusText: 'Bad Request' });
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(messages()).toContain('The day is taken.');
    });
    expect(form.getRawValue().title).toBe('Renamed');
    expect(navigate).not.toHaveBeenCalled();
  });

  it('deletes only after the question', async () => {
    const { http, element, navigate } = edit();
    element.querySelector<HTMLButtonElement>('.mm-btn-danger-outline')!.click();
    http.expectNone((r) => r.method === 'DELETE');
    await answerQuestion(entry.title, 'Delete');
    http.expectOne({ method: 'DELETE', url }).flush(null);
    await vi.waitFor(() => expect(navigate).toHaveBeenCalledOnce());
  });

  it('has no Delete without the Delete right', () => {
    expect(edit([AccessRight.Edit]).element.querySelector('.mm-btn-danger-outline')).toBeNull();
  });

  it('says so and saves nothing when the entry is gone', () => {
    const { http, form, submit, messages } = edit(undefined, NOTHING);
    expect(messages()[0]).toContain('This entry was not found.');
    form.patchValue({ title: 'Anything' });

    submit();

    http.expectNone((r) => r.method === 'PUT');
  });
});
