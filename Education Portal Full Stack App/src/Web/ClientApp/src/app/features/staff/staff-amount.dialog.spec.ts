import { describe, expect, it, vi } from 'vitest';
import { json } from '../../shared/testing/http-test-helpers';
import { renderDialog } from '../../shared/testing/render-dialog';
import { StaffAmountData, StaffAmountDialog } from './staff-amount.dialog';

const data = (kind: StaffAmountData['kind'], amount: number | null = null): StaffAmountData => ({ kind, staffId: 'staff-3', staffName: 'Sara Noor', amount });
const SALARY = '/api/StaffProfiles/staff-3/salary-changes';
const ALLOWANCE = '/api/StaffProfiles/staff-3/allowance';

describe('StaffAmountDialog', () => {
  it('requests a salary change and closes with saved', async () => {
    const { http, close, type, submit } = renderDialog(StaffAmountDialog, data('salary'));
    type('amount', '85000');

    submit();

    const request = http.expectOne((r) => r.method === 'POST' && r.url === SALARY);
    expect(JSON.parse(request.request.body as string)).toEqual({ staffId: 'staff-3', amount: 85000 });
    request.flush(json('change-1'));
    await vi.waitFor(() => expect(close).toHaveBeenCalledWith(true));
  });

  it('starts with the present allowance and saves another one', async () => {
    const { http, close, element, type, submit } = renderDialog(StaffAmountDialog, data('allowance', 150));
    expect(element.querySelector('input')!.value).toBe('150');
    type('amount', '175.5');

    submit();

    const request = http.expectOne((r) => r.method === 'PUT' && r.url === ALLOWANCE);
    expect(JSON.parse(request.request.body as string)).toEqual({ id: 'staff-3', amount: 175.5 });
    request.flush(null);
    await vi.waitFor(() => expect(close).toHaveBeenCalledWith(true));
  });

  it('accepts 0, which removes the allowance', () => {
    const { http, type, submit } = renderDialog(StaffAmountDialog, data('allowance', 150));
    type('amount', '0');

    submit();

    expect(JSON.parse(http.expectOne(ALLOWANCE).request.body as string)).toEqual({ id: 'staff-3', amount: 0 });
  });

  it.each([
    ['salary', '', 'Enter the new salary.'],
    ['salary', '0', 'Enter an amount above 0'],
    ['salary', '10000001', 'Enter an amount above 0'],
    ['allowance', '', 'Enter the allowance.'],
    ['allowance', '-1', 'Enter an amount from 0'],
    ['allowance', '10000001', 'Enter an amount from 0'],
    ['allowance', '150.555', 'at most two decimals'],
  ] as const)('sends nothing for the %s "%s" and says why', (kind, amount, message) => {
    const { http, element, type, submit } = renderDialog(StaffAmountDialog, data(kind));
    type('amount', amount);

    submit();

    http.expectNone(() => true);
    expect(element.querySelector('mat-error')!.textContent).toContain(message);
  });

  it('shows why the server refused and keeps the amount', async () => {
    const { fixture, http, close, element, type, submit } = renderDialog(StaffAmountDialog, data('salary'));
    type('amount', '85000');
    submit();

    http.expectOne(SALARY).flush(json({ errors: { StaffId: ['Another change is waiting.'] } }), { status: 400, statusText: 'Bad Request' });

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.querySelector('[role="alert"]')?.textContent).toContain('Another change is waiting.');
    });
    expect(element.querySelector('input')!.value).toBe('85000');
    expect(close).not.toHaveBeenCalled();
  });
});
