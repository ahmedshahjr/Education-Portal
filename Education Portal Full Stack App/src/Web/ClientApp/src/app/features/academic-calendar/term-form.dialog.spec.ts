import { describe, expect, it, vi } from 'vitest';
import { expectCancelToAsk, renderFormDialog } from '../../shared/testing/form-test-helpers';
import { json } from '../../shared/testing/http-test-helpers';
import { AcademicYearStatus } from '../../web-api-client';
import { TermRow, YearRow } from './academic-year.rows';
import { TermFormData, TermFormDialog } from './term-form.dialog';

const term: TermRow = { id: 't1', name: 'Autumn', sequence: 1, startDate: new Date(2026, 7, 1), endDate: new Date(2026, 11, 20) };
const year: YearRow = {
  id: 'y1', name: '2026-2027', startDate: new Date(2026, 7, 1), endDate: new Date(2027, 5, 30), isCurrent: true, status: AcademicYearStatus.Active, terms: [term],
};
const adding: TermFormData = { year, term: null };
const typed = { name: ' Spring ', startDate: new Date(2027, 0, 10), endDate: new Date(2027, 5, 30) };

describe('TermFormDialog', () => {
  it('adds a term after the last one of the year', async () => {
    const { http, form, submit, close } = renderFormDialog(TermFormDialog, adding);
    expect(form.getRawValue().sequence).toBe(2);
    form.patchValue(typed);

    submit();

    const request = http.expectOne({ method: 'POST', url: '/api/AcademicYears/y1/terms' });
    expect(JSON.parse(request.request.body as string)).toEqual({ name: 'Spring', sequence: 2, startDate: '2027-01-10', endDate: '2027-06-30' });
    request.flush(json('t2'));
    await vi.waitFor(() => expect(close).toHaveBeenCalledWith(true));
  });

  it('starts at 1 for a year without terms', () => {
    const empty = renderFormDialog(TermFormDialog, { year: { ...year, terms: [] }, term: null });
    expect(empty.form.getRawValue().sequence).toBe(1);
  });

  it('stops at 12, the last order the server takes', () => {
    const full = renderFormDialog(TermFormDialog, { year: { ...year, terms: [{ ...term, sequence: 12 }] }, term: null });
    expect(full.form.getRawValue().sequence).toBe(12);
  });

  it.each([
    ['no name', { name: '' }, 'This field is required.'],
    ['an order of 0', { sequence: 0 }, '1 for the first term, up to 12.'],
    ['an order over 12', { sequence: 13 }, '1 for the first term, up to 12.'],
    ['no dates', { startDate: null, endDate: null }, 'Choose a start and an end date.'],
    ['a start before the year', { startDate: new Date(2026, 6, 31) }, 'Inside the academic year, without overlapping another term.'],
    ['an end after the year', { endDate: new Date(2027, 6, 1) }, 'Inside the academic year, without overlapping another term.'],
    ['an end before the start', { endDate: new Date(2027, 0, 9) }, 'The end date cannot be before the start date.'],
  ])('sends nothing for %s and says why', (_, wrong, message) => {
    const { http, form, submit, messages } = renderFormDialog(TermFormDialog, adding);
    form.patchValue({ ...typed, ...wrong });

    submit();

    http.expectNone((r) => r.method === 'POST');
    expect(messages()).toContain(message);
  });

  it('edits a term, shows why the server refused it and keeps what was typed', async () => {
    const { fixture, http, form, submit, messages, close } = renderFormDialog(TermFormDialog, { year, term });
    expect(form.getRawValue()).toMatchObject({ name: 'Autumn', sequence: 1 });
    form.patchValue({ name: 'First term' });

    submit();

    const request = http.expectOne({ method: 'PUT', url: '/api/AcademicYears/terms/t1' });
    expect(JSON.parse(request.request.body as string)).toEqual({ name: 'First term', sequence: 1, startDate: '2026-08-01', endDate: '2026-12-20' });
    request.flush(json({ errors: { StartDate: ['The term overlaps another term.'] } }), { status: 400, statusText: 'Bad Request' });
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(messages()).toContain('The term overlaps another term.');
    });
    expect(form.getRawValue().name).toBe('First term');
    expect(close).not.toHaveBeenCalled();
  });

  it('asks before Cancel loses typed changes', async () => {
    await expectCancelToAsk(renderFormDialog(TermFormDialog, adding));
  });
});
