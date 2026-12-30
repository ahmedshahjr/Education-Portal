import { describe, expect, it, vi } from 'vitest';
import { answerQuestion, renderFormPage } from '../../shared/testing/form-test-helpers';
import { json } from '../../shared/testing/http-test-helpers';
import { AccessRight, HolidayAudience, HolidayType } from '../../web-api-client';
import { HolidayFormPage } from './holiday-form.page';

const CAMPUS = '0190f3a0-0000-7000-8000-000000000003';
const entry = { id: 'h1', campusId: CAMPUS, title: 'Spring break', startDate: '2027-03-01', endDate: '2027-03-05', type: 'Vacation', appliesTo: 'Both', isTentative: true };

function render(route: Parameters<typeof renderFormPage>[1], rights?: readonly AccessRight[]) {
  const page = renderFormPage(HolidayFormPage, route, rights);
  page.http.expectOne('/api/Campuses').flush(json([{ id: CAMPUS, name: 'North' }]));
  return page;
}

describe('HolidayFormPage: add', () => {
  it('adds a holiday for the whole school on the chosen day and goes back to it', async () => {
    const { http, form, submit, navigate, fixture } = render({ query: { day: '2027-04-05' } });
    form.patchValue({ title: '  Founders day ', type: HolidayType.School, appliesTo: HolidayAudience.Students });
    form.markAsDirty();
    expect(fixture.componentInstance.hasUnsavedChanges()).toBe(true);

    submit();

    const request = http.expectOne({ method: 'POST', url: '/api/SchoolCalendar/holidays' });
    expect(JSON.parse(request.request.body as string)).toEqual({
      title: 'Founders day', startDate: '2027-04-05', endDate: '2027-04-05', type: 'School', appliesTo: 'Students', isTentative: false,
    });
    request.flush(json('new'));
    await vi.waitFor(() => expect(navigate).toHaveBeenCalledWith(['/academic-calendar'], { queryParams: { day: '2027-04-05', campusId: null } }));
    expect(fixture.componentInstance.hasUnsavedChanges()).toBe(false);
  });

  it.each([
    ['no title', { title: '' }, 'This field is required.'],
    ['no dates', { startDate: null, endDate: null }, 'Choose a start and an end date.'],
    ['an end before the start', { endDate: new Date(2027, 3, 4) }, 'The end date cannot be before the start date.'],
    ['120 days from its first day', { endDate: new Date(2027, 3, 5 + 120) }, 'A holiday must be under 120 days long.'],
  ])('sends nothing for %s and says why', (_, wrong, message) => {
    const { http, form, submit, messages } = render({ query: { day: '2027-04-05' } });
    form.patchValue({ title: 'A day', ...wrong });

    submit();

    http.expectNone((r) => r.method === 'POST');
    expect(messages()).toContain(message);
  });

  it('accepts a holiday of 119 days, the last one under the limit', () => {
    const { form } = render({ query: { day: '2027-04-05' } });

    form.patchValue({ title: 'Long break', endDate: new Date(2027, 3, 5 + 119) });

    expect(form.valid).toBe(true);
  });
});

describe('HolidayFormPage: edit', () => {
  async function edit(rights?: readonly AccessRight[], holidays: unknown[] = [entry]) {
    const page = render({ params: { holidayId: 'h1' }, query: { day: '2027-03-01' } }, rights);
    const request = page.http.expectOne((r) => r.url === '/api/SchoolCalendar');
    expect(request.request.params.get('from')).toBe('2027-03-01');
    expect(request.request.params.get('to')).toBe('2027-03-31');
    request.flush({ holidays, events: [], schoolEvents: [] });
    page.fixture.detectChanges();
    return page;
  }

  it('opens with the saved values, shows why the server refused the save and keeps what was typed', async () => {
    const { fixture, http, form, submit, messages, navigate } = await edit();
    form.patchValue({ title: 'Renamed' });

    submit();

    const put = http.expectOne({ method: 'PUT', url: '/api/SchoolCalendar/holidays/h1' });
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
    http.expectOne({ method: 'DELETE', url: '/api/SchoolCalendar/holidays/h1' }).flush(null);
    await vi.waitFor(() => expect(navigate).toHaveBeenCalledOnce());
  });

  it('has no Delete without the Delete right', async () => {
    const { element } = await edit([AccessRight.Edit]);

    expect(element.querySelector('.mm-btn-danger-outline')).toBeNull();
  });

  it('says so and saves nothing when the holiday is gone', async () => {
    const { http, form, submit, messages } = await edit(undefined, []);
    expect(messages()[0]).toContain('This entry was not found.');
    form.patchValue({ title: 'Anything' });

    submit();

    http.expectNone((r) => r.method === 'PUT');
  });
});
