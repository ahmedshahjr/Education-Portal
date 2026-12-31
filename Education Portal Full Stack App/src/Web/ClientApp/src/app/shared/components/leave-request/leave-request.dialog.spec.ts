import { Observable, of, throwError } from 'rxjs';
import { describe, expect, it, vi } from 'vitest';
import { LeaveType } from '../../../web-api-client';
import { expectCancelToAsk, renderFormDialog } from '../../testing/form-test-helpers';
import { LeaveRequest, LeaveRequestDialog } from './leave-request.dialog';

const typed = { type: LeaveType.Sick, startDate: '2027-01-10', endDate: '2027-01-10', reason: ' Fever ' };

function render(answer: () => Observable<unknown> = () => of('leave-1'), types: readonly LeaveType[] = [LeaveType.Annual, LeaveType.Sick]) {
  const send = vi.fn((_request: LeaveRequest) => answer());
  return { ...renderFormDialog(LeaveRequestDialog, { subject: 'Ali Khan', types, send }), send };
}

describe('LeaveRequestDialog', () => {
  it('sends one day of leave with the reason trimmed, and closes', () => {
    const { form, submit, send, close, element } = render();
    expect(element.textContent).toContain('Ali Khan');
    form.setValue(typed);

    submit();

    expect(send).toHaveBeenCalledExactlyOnceWith({ ...typed, reason: 'Fever' });
    expect(close).toHaveBeenCalledWith(true);
  });

  it('asks for no leave type when there is none to choose', () => {
    const { form, submit, send, element } = render(undefined, []);
    expect(element.querySelector('mat-select')).toBeNull();
    form.patchValue({ startDate: '2027-01-10', endDate: '2027-01-12', reason: 'Family wedding' });

    submit();

    expect(send).toHaveBeenCalledExactlyOnceWith({ type: null, startDate: '2027-01-10', endDate: '2027-01-12', reason: 'Family wedding' });
  });

  it.each([
    ['no first day', { startDate: '' }, 'Choose a day.'],
    ['no last day', { endDate: '' }, 'Choose a day.'],
    ['a last day before the first', { endDate: '2027-01-09' }, 'The last day cannot be before the first day.'],
    ['a first day moved after the last', { endDate: '2027-01-12', startDate: '2027-01-13' }, 'The last day cannot be before the first day.'],
    ['no reason', { reason: '' }, 'Give a reason of at most 500 characters.'],
    ['a blank reason', { reason: '   ' }, 'Give a reason of at most 500 characters.'],
    ['a reason over the limit', { reason: 'x'.repeat(501) }, 'Give a reason of at most 500 characters.'],
  ])('sends nothing for %s and says why', (_, wrong, message) => {
    const { form, submit, send, messages } = render();
    form.setValue(typed);
    form.patchValue(wrong);

    submit();

    expect(messages()).toEqual([message]);
    expect(send).not.toHaveBeenCalled();
  });

  it('shows why the request was refused and keeps what was typed', () => {
    const { form, submit, close, messages } = render(() => throwError(() => ({ status: 400, response: JSON.stringify({ errors: { StartDate: ['These days are already asked for.'] } }) })));
    form.setValue(typed);

    submit();

    expect(messages()).toEqual(['These days are already asked for.']);
    expect(form.getRawValue()).toEqual(typed);
    expect(close).not.toHaveBeenCalled();
  });

  it('asks before a typed request is lost', async () => {
    await expectCancelToAsk(render());
  });
});
