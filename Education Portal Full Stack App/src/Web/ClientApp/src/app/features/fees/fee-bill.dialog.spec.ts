import { describe, expect, it, vi } from 'vitest';
import { json } from '../../shared/testing/http-test-helpers';
import { ClassLevel } from '../../web-api-client';
import { refusal, renderFormDialog } from '../finance-shared/finance-test-helpers';
import { FeeBillDialog } from './fee-bill.dialog';

const URL = '/api/FeeInvoices/bill';
const typed = { academicYear: '2026-2027', billingPeriod: '2026-09', level: null, section: '' };
const render = () => renderFormDialog(FeeBillDialog, { campusId: 'campus-1', campusName: 'North' });

describe('FeeBillDialog (integration)', () => {
  it('bills the whole campus when no grade or section is chosen, and closes with the period', async () => {
    const { http, element, form, submit, close } = render();
    expect(element.textContent).toContain('North');

    form.setValue(typed);
    submit();

    const request = http.expectOne(URL);
    expect(JSON.parse(request.request.body as string)).toEqual({ campusId: 'campus-1', academicYear: '2026-2027', billingPeriod: '2026-09' });
    request.flush(json({ created: 3, skipped: 0 }));
    await vi.waitFor(() => expect(close).toHaveBeenCalledWith('2026-09'));
  });

  it('bills only the chosen grade and section', () => {
    const { http, form, submit } = render();
    form.setValue({ ...typed, level: ClassLevel.Class1, section: ' A ' });
    submit();

    expect(JSON.parse(http.expectOne(URL).request.body as string)).toEqual(expect.objectContaining({ level: 'Class1', section: 'A' }));
  });

  it.each([
    ['no academic year', { academicYear: '' }, 'Enter an academic year'],
    ['an academic year longer than the server limit', { academicYear: '2026-20277' }, 'Enter an academic year'],
    ['no billing period', { billingPeriod: '' }, 'Use the form YYYY-MM'],
    ['a billing period that is not YYYY-MM', { billingPeriod: '2026-13' }, 'Use the form YYYY-MM'],
    ['a section longer than the server limit', { section: 'x'.repeat(51) }, 'Use up to 50 characters.'],
  ])('refuses %s before any request is sent', async (_, wrong, message) => {
    const { http, form, submit, shows } = render();
    form.setValue({ ...typed, ...wrong });

    submit();

    await shows(message);
    http.expectNone(URL);
  });

  it('shows why the server refused the run and keeps what was typed', async () => {
    const { http, form, submit, shows, close } = render();
    form.setValue(typed);
    submit();

    http.expectOne(URL).flush(...refusal('The period is locked.'));

    await shows('The period is locked.');
    expect(form.value).toEqual(typed);
    expect(close).not.toHaveBeenCalled();
  });
});
