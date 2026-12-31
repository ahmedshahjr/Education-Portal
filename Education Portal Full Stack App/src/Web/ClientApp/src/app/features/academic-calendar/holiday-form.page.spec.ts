import { describe, expect, it, vi } from 'vitest';
import { renderFormPage } from '../../shared/testing/form-test-helpers';
import { json } from '../../shared/testing/http-test-helpers';
import { HolidayAudience, HolidayType } from '../../web-api-client';
import { HolidayFormPage } from './holiday-form.page';

const CAMPUS = '0190f3a0-0000-7000-8000-000000000003';

function render(route: Parameters<typeof renderFormPage>[1]) {
  const page = renderFormPage(HolidayFormPage, route);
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
