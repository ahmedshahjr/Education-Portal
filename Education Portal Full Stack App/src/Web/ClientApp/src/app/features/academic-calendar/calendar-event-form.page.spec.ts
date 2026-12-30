import { describe, expect, it, vi } from 'vitest';
import { answerQuestion, renderFormPage } from '../../shared/testing/form-test-helpers';
import { json } from '../../shared/testing/http-test-helpers';
import { AccessRight, CalendarEventAudience, CalendarEventType } from '../../web-api-client';
import { CalendarEventFormPage } from './calendar-event-form.page';

const CAMPUS = '0190f3a0-0000-7000-8000-000000000003';
const entry = { id: 'e1', campusId: CAMPUS, title: 'Sports day', description: 'On the field', eventDate: '2027-03-02', startTime: '09:00:00', endTime: '12:00:00', type: 'Sports', audience: 'All' };

function render(route: Parameters<typeof renderFormPage>[1], rights?: readonly AccessRight[]) {
  const page = renderFormPage(CalendarEventFormPage, route, rights);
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

describe('CalendarEventFormPage: edit', () => {
  async function edit(rights?: readonly AccessRight[], events: unknown[] = [entry]) {
    const page = render({ params: { eventId: 'e1' }, query: { day: '2027-03-02' } }, rights);
    const request = page.http.expectOne((r) => r.url === '/api/SchoolCalendar');
    expect(request.request.params.get('from')).toBe('2027-03-01');
    expect(request.request.params.get('to')).toBe('2027-03-31');
    request.flush({ holidays: [], events, schoolEvents: [] });
    page.fixture.detectChanges();
    return page;
  }

  it('opens with the saved values, shows why the server refused the save and keeps what was typed', async () => {
    const { fixture, http, form, submit, messages, navigate } = await edit();
    form.patchValue({ title: 'Renamed' });

    submit();

    const put = http.expectOne({ method: 'PUT', url: '/api/SchoolCalendar/events/e1' });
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

  it('deletes only after the question, and offers it only with the Delete right', async () => {
    const { http, element, navigate } = await edit();
    element.querySelector<HTMLButtonElement>('.mm-btn-danger-outline')!.click();
    http.expectNone((r) => r.method === 'DELETE');
    await answerQuestion(entry.title, 'Delete');
    http.expectOne({ method: 'DELETE', url: '/api/SchoolCalendar/events/e1' }).flush(null);
    await vi.waitFor(() => expect(navigate).toHaveBeenCalledOnce());
  });

  it('has no Delete without the Delete right', async () => {
    const { element } = await edit([AccessRight.Edit]);

    expect(element.querySelector('.mm-btn-danger-outline')).toBeNull();
  });

  it('says so and saves nothing when the event is gone', async () => {
    const { http, form, submit, messages } = await edit(undefined, []);
    expect(messages()[0]).toContain('This entry was not found.');
    form.patchValue({ title: 'Anything' });

    submit();

    http.expectNone((r) => r.method === 'PUT');
  });
});
