import { describe, expect, it, vi } from 'vitest';
import { renderFormPage } from '../../shared/testing/form-test-helpers';
import { json } from '../../shared/testing/http-test-helpers';
import { CalendarEventAudience, CalendarEventType } from '../../web-api-client';
import { CalendarEventFormPage } from './calendar-event-form.page';

const CAMPUS = '0190f3a0-0000-7000-8000-000000000003';

function render(route: Parameters<typeof renderFormPage>[1]) {
  const page = renderFormPage(CalendarEventFormPage, route);
  page.http.expectOne('/api/Campuses').flush(json([{ id: CAMPUS, name: 'North' }]));
  return page;
}

describe('CalendarEventFormPage: add', () => {
  it('adds an event for the campus the calendar was filtered to and goes back to its day', async () => {
    const { http, form, submit, navigate, fixture } = render({ query: { day: '2027-04-05', campusId: CAMPUS } });
    form.patchValue({ title: ' Assembly ', startTime: '08:00', endTime: '09:30', type: CalendarEventType.Function, audience: CalendarEventAudience.Parents });
    form.markAsDirty();
    expect(fixture.componentInstance.hasUnsavedChanges()).toBe(true);

    submit();

    const request = http.expectOne({ method: 'POST', url: '/api/SchoolCalendar/events' });
    expect(JSON.parse(request.request.body as string)).toEqual({
      title: 'Assembly', campusId: CAMPUS, eventDate: '2027-04-05', startTime: '08:00:00', endTime: '09:30:00', type: 'Function', audience: 'Parents',
    });
    request.flush(json('new'));
    await vi.waitFor(() => expect(navigate).toHaveBeenCalledWith(['/academic-calendar'], { queryParams: { day: '2027-04-05', campusId: CAMPUS } }));
    expect(fixture.componentInstance.hasUnsavedChanges()).toBe(false);
  });

  it.each([
    ['no title', { title: '' }, 'This field is required.'],
    ['no date', { eventDate: null }, 'Choose a date.'],
    ['an end time without a start time', { endTime: '10:00' }, 'Give a start time before an end time.'],
    ['an end at the moment it starts', { startTime: '08:00', endTime: '08:00' }, 'The end time must be after the start time.'],
  ])('sends nothing for %s and says why', (_, wrong, message) => {
    const { http, form, submit, messages } = render({ query: { day: '2027-04-05' } });
    form.patchValue({ title: 'A day', ...wrong });

    submit();

    http.expectNone((r) => r.method === 'POST');
    expect(messages()).toContain(message);
  });

  it('accepts an event that ends after it starts, and one without times', () => {
    const { form } = render({ query: { day: '2027-04-05' } });

    form.patchValue({ title: 'Assembly' });
    expect(form.valid).toBe(true);
    form.patchValue({ startTime: '08:00', endTime: '13:00' });
    expect(form.valid).toBe(true);
  });
});
