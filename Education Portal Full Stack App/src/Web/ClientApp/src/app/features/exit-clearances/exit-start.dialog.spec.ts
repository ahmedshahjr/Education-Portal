import { describe, expect, it, vi } from 'vitest';
import { json, until } from '../../shared/testing/http-test-helpers';
import { renderDialog } from '../../shared/testing/render-dialog';
import { CampusDto, ExitType, UserDetailsDto } from '../../web-api-client';
import { ExitStartDialog } from './exit-start.dialog';

const URL = '/api/ExitClearances';
const filled = { campusId: 'campus-1', staffId: 'person-1', type: ExitType.Termination, exitDate: new Date(2026, 11, 31), reason: 'Contract ended' };

const render = () =>
  renderDialog(ExitStartDialog, {
    campuses: [CampusDto.fromJS({ id: 'campus-1', name: 'Main campus' })],
    staff: [UserDetailsDto.fromJS({ id: 'person-1', firstName: 'Ali', lastName: 'Khan' })],
    campusId: '',
    staffId: '',
  });

describe('ExitStartDialog (integration)', () => {
  it.each([
    ['no campus', { campusId: '' }, 'Choose a campus.'],
    ['no person', { staffId: '' }, 'Choose a person.'],
    ['no exit date', { exitDate: null }, 'Choose the exit date.'],
    ['a blank reason', { reason: '   ' }, 'Give a reason for the exit, up to 500 characters.'],
    ['a reason over 500 characters', { reason: 'a'.repeat(501) }, 'Give a reason for the exit, up to 500 characters.'],
  ])('does not start an exit with %s', (_case, change, message) => {
    const { fixture, element, http, submit } = render();
    fixture.componentInstance['form'].setValue({ ...filled, ...change });

    submit();

    expect(element.textContent).toContain(message);
    http.expectNone(URL);
  });

  it('starts the exit, then closes', async () => {
    const { fixture, http, close, submit } = render();
    fixture.componentInstance['form'].setValue(filled);

    submit();

    const request = http.expectOne({ method: 'POST', url: URL });
    expect(JSON.parse(request.request.body as string)).toEqual({ campusId: 'campus-1', staffId: 'person-1', type: 'Termination', exitDate: '2026-12-31', reason: 'Contract ended' });
    request.flush(json('exit-1'));
    await vi.waitFor(() => expect(close).toHaveBeenCalledWith(true));
  });

  it('shows the server message and keeps what was typed', async () => {
    const { fixture, element, http, close, submit } = render();
    fixture.componentInstance['form'].setValue(filled);

    submit();
    http.expectOne(URL).flush(json({ errors: { staffId: ['This person already has an open exit.'] } }), { status: 400, statusText: 'Bad Request' });

    await until(fixture, () => expect(element.textContent).toContain('This person already has an open exit.'));
    expect(fixture.componentInstance['form'].getRawValue()).toEqual(filled);
    expect(close).not.toHaveBeenCalled();
  });
});
