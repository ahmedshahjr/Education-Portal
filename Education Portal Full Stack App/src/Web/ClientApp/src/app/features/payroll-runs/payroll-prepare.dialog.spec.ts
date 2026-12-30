import { describe, expect, it, vi } from 'vitest';
import { json } from '../../shared/testing/http-test-helpers';
import { refusal, renderFormDialog } from '../finance-shared/finance-test-helpers';
import { PayrollPrepareDialog } from './payroll-prepare.dialog';

const URL = '/api/PayrollRuns';
const typed = { campusId: 'campus-1', billingMonth: new Date(2027, 1, 15) };
const render = () => renderFormDialog(PayrollPrepareDialog, { campuses: [{ id: 'campus-1', name: 'Main campus' }], campusId: 'campus-1' });

describe('PayrollPrepareDialog (integration)', () => {
  it('prepares the run from the first day of the chosen month and closes with its campus', async () => {
    const { http, form, submit, close } = render();
    form.setValue(typed);
    submit();
    submit();

    const post = http.expectOne(URL);
    const body = JSON.parse(post.request.body as string);
    expect(body.campusId).toBe('campus-1');
    expect(body.billingMonth).toContain('2027-02-01');
    post.flush(json('run-1'));
    await vi.waitFor(() => expect(close).toHaveBeenCalledWith('campus-1'));
  });

  it.each([
    ['no campus', { campusId: '' }, 'Choose a campus.'],
    ['no month', { billingMonth: null }, 'Choose the billing month.'],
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

    http.expectOne(URL).flush(...refusal('This month already has a payroll run.'));

    await shows('This month already has a payroll run.');
    expect(form.value).toEqual(typed);
    expect(close).not.toHaveBeenCalled();
  });
});
