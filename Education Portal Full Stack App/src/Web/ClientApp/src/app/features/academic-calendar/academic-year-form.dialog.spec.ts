import { describe, expect, it, vi } from 'vitest';
import { expectCancelToAsk, renderFormDialog } from '../../shared/testing/form-test-helpers';
import { json } from '../../shared/testing/http-test-helpers';
import { AcademicYearStatus } from '../../web-api-client';
import { AcademicYearFormDialog } from './academic-year-form.dialog';
import { YearRow } from './academic-year.rows';

const YEAR = '0190f3a0-0000-7000-8000-000000000101';
const year: YearRow = {
  id: YEAR, name: '2026-2027', startDate: new Date(2026, 7, 1), endDate: new Date(2027, 5, 30), isCurrent: true, status: AcademicYearStatus.Active, terms: [],
};
const typed = { name: ' 2027-2028 ', startDate: new Date(2027, 7, 1), endDate: new Date(2028, 5, 30) };

const daysAfter = (start: Date, days: number) => new Date(start.getFullYear(), start.getMonth(), start.getDate() + days);

describe('AcademicYearFormDialog', () => {
  it('adds a year with its dates as calendar days', async () => {
    const { http, form, submit, close } = renderFormDialog(AcademicYearFormDialog, null);
    form.patchValue(typed);

    submit();

    const request = http.expectOne({ method: 'POST', url: '/api/AcademicYears' });
    expect(JSON.parse(request.request.body as string)).toEqual({ name: '2027-2028', startDate: '2027-08-01', endDate: '2028-06-30', isCurrent: false });
    request.flush(json(YEAR));
    await vi.waitFor(() => expect(close).toHaveBeenCalledWith(true));
  });

  it.each([
    ['no name', { name: '' }, 'This field is required.'],
    ['no dates', { startDate: null, endDate: null }, 'Choose a start and an end date.'],
    ['an end before the start', { endDate: new Date(2027, 6, 31) }, 'The end date cannot be before the start date.'],
    ['731 days from its first day', { endDate: daysAfter(typed.startDate, 731) }, 'An academic year must be under two years long.'],
  ])('sends nothing for %s and says why', (_, wrong, message) => {
    const { http, form, submit, messages } = renderFormDialog(AcademicYearFormDialog, null);
    form.patchValue({ ...typed, ...wrong });

    submit();

    http.expectNone((r) => r.method === 'POST');
    expect(messages()).toContain(message);
  });

  it('accepts a year of 730 days from its first day', () => {
    const { form } = renderFormDialog(AcademicYearFormDialog, null);

    form.patchValue({ ...typed, endDate: daysAfter(typed.startDate, 730) });

    expect(form.valid).toBe(true);
  });

  it('changes the status of an existing year, shows the server message when it refuses, and keeps what was typed', async () => {
    const { fixture, http, form, submit, messages, close } = renderFormDialog(AcademicYearFormDialog, year);
    expect(form.getRawValue()).toMatchObject({ name: '2026-2027', status: 'Active' });
    form.patchValue({ status: AcademicYearStatus.Closed });

    submit();

    const request = http.expectOne({ method: 'PUT', url: `/api/AcademicYears/${YEAR}` });
    expect(JSON.parse(request.request.body as string)).toEqual({ name: '2026-2027', startDate: '2026-08-01', endDate: '2027-06-30', status: 'Closed' });
    request.flush(json({ errors: { EndDate: ['The academic year overlaps another year.'] } }), { status: 400, statusText: 'Bad Request' });
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(messages()).toContain('The academic year overlaps another year.');
    });
    expect(form.getRawValue().status).toBe('Closed');
    expect(close).not.toHaveBeenCalled();
  });

  it('asks before Cancel loses typed changes', async () => {
    await expectCancelToAsk(renderFormDialog(AcademicYearFormDialog, null));
  });
});
