import { afterEach, describe, expect, it, vi } from 'vitest';
import { answerYes, closeDialogs } from '../../shared/testing/confirm-question';
import { json, until } from '../../shared/testing/http-test-helpers';
import { renderDialog } from '../../shared/testing/render-dialog';
import { StudentLeavingBlockersDto, StudentProfileDto, StudentStatus } from '../../web-api-client';
import { StudentStatusChangeDialog } from './student-status-change.dialog';

const URL = '/api/Students/stu-1/status';
const profile = StudentProfileDto.fromJS({ id: 'stu-1', firstName: 'Ali', lastName: 'Khan', admissionDate: '2026-12-17', status: 'Active' });
const clear = StudentLeavingBlockersDto.fromJS({ openLibraryLoans: 0, heldAssets: 0, feesOutstanding: 0, canLeave: true });
const owing = StudentLeavingBlockersDto.fromJS({ openLibraryLoans: 0, heldAssets: 0, feesOutstanding: 500, canLeave: false });

const render = (clearance = clear) =>
  renderDialog(StudentStatusChangeDialog, {
    profile,
    targets: [StudentStatus.Suspended, StudentStatus.Withdrawn, StudentStatus.TransferredOut],
    status: StudentStatus.Suspended,
    clearance,
  });
const filled = { status: StudentStatus.Suspended, reason: 'Fee dispute', effectiveDate: new Date(2026, 11, 20) };

afterEach(closeDialogs);

describe('StudentStatusChangeDialog', () => {
  it.each([
    ['a blank reason', { reason: '   ' }, 'Give a reason for the change.'],
    ['no effective date', { effectiveDate: null }, 'Choose the day the change takes effect.'],
    ['an effective date before the admission date', { effectiveDate: new Date(2026, 11, 16) }, 'cannot take effect before the admission date'],
  ])('refuses %s without sending a request', (_case, change, message) => {
    const { fixture, element, http, submit } = render();
    fixture.componentInstance['form'].setValue({ ...filled, ...change });

    submit();

    expect(element.textContent).toContain(message);
    http.expectNone(URL);
  });

  it('sends a suspension on the admission date without another question', async () => {
    const { fixture, element, http, close, submit } = render(owing);
    expect(element.textContent).toContain('Ali Khan');
    fixture.componentInstance['form'].setValue({ ...filled, reason: ' Fee dispute ', effectiveDate: new Date(2026, 11, 17) });

    submit();

    const request = http.expectOne({ method: 'POST', url: URL });
    expect(JSON.parse(request.request.body as string)).toEqual({ studentId: 'stu-1', status: 'Suspended', reason: 'Fee dispute', effectiveDate: '2026-12-17' });
    request.flush(json({ status: 'Suspended', transferCertificateNumber: null }));
    await vi.waitFor(() => expect(close).toHaveBeenCalledWith(true));
  });

  it('blocks a withdrawal while the student still owes fees and sends nothing', () => {
    const { fixture, element, http, submit } = render(owing);
    fixture.componentInstance['form'].setValue({ ...filled, status: StudentStatus.Withdrawn });

    submit();

    expect(element.textContent).toContain('cannot leave yet');
    expect(document.querySelector('app-confirm-dialog')).toBeNull();
    http.expectNone(URL);
  });

  it('asks before the student leaves, then sends the change', async () => {
    const { fixture, http, close, submit } = render();
    fixture.componentInstance['form'].setValue({ ...filled, status: StudentStatus.Withdrawn, reason: '  Family relocated  ' });

    submit();
    http.expectNone(URL);
    await answerYes('Ali Khan · Withdrawn');

    const request = await vi.waitFor(() => http.expectOne({ method: 'POST', url: URL }));
    expect(JSON.parse(request.request.body as string)).toMatchObject({ studentId: 'stu-1', status: 'Withdrawn', reason: 'Family relocated' });
    request.flush(json({ status: 'Withdrawn', transferCertificateNumber: 'TC-2026-0001' }));
    await vi.waitFor(() => expect(close).toHaveBeenCalledWith(true));
  });

  it('shows the server message and keeps what was typed', async () => {
    const { fixture, element, http, close, submit } = render();
    fixture.componentInstance['form'].setValue(filled);

    submit();
    http.expectOne(URL).flush(json({ errors: { status: ['The month is locked.'] } }), { status: 400, statusText: 'Bad Request' });

    await until(fixture, () => expect(element.textContent).toContain('The month is locked.'));
    expect(fixture.componentInstance['form'].getRawValue()).toEqual(filled);
    expect(close).not.toHaveBeenCalled();
  });
});
