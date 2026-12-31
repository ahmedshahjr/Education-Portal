import { describe, expect, it, vi } from 'vitest';
import { json, until } from '../../shared/testing/http-test-helpers';
import { renderDialog } from '../../shared/testing/render-dialog';
import { AdmissionEnquiryDto, EnquiryStatus } from '../../web-api-client';
import { CloseEnquiryDialog } from './close-enquiry.dialog';

const URL = '/api/Admissions/enquiries/e-1/status';
const render = () => renderDialog(CloseEnquiryDialog, AdmissionEnquiryDto.fromJS({ id: 'e-1', childName: 'Ali Khan' }));

describe('CloseEnquiryDialog (integration)', () => {
  it('names the child and says that the step is final', () => {
    const { element } = render();

    expect(element.textContent).toContain('Ali Khan');
    expect(element.textContent).toContain('cannot be opened again');
  });

  it.each([
    ['no outcome', { outcome: '', reason: 'No place' }, 'Choose an outcome.'],
    ['no reason', { outcome: EnquiryStatus.Closed, reason: '' }, 'Give a reason.'],
    ['a reason of spaces', { outcome: EnquiryStatus.Rejected, reason: '   ' }, 'Give a reason.'],
  ] as const)('does not send a close request with %s', (_case, value, message) => {
    const { fixture, element, http, submit } = render();
    fixture.componentInstance['form'].setValue(value);

    submit();

    expect(element.textContent).toContain(message);
    http.expectNone(URL);
  });

  it('refuses a reason over 500 characters', () => {
    const reason = render().fixture.componentInstance['form'].controls.reason;

    reason.setValue('a'.repeat(500));
    expect(reason.valid).toBe(true);
    reason.setValue('a'.repeat(501));
    expect(reason.valid).toBe(false);
  });

  it('rejects the enquiry and sends the trimmed reason to the server', async () => {
    const { fixture, http, close, submit } = render();
    fixture.componentInstance['form'].setValue({ outcome: EnquiryStatus.Rejected, reason: '  No place this year  ' });

    submit();

    const put = http.expectOne({ method: 'PUT', url: URL });
    expect(JSON.parse(put.request.body as string)).toEqual({ enquiryId: 'e-1', status: EnquiryStatus.Rejected, closingReason: 'No place this year' });
    put.flush(null, { status: 204, statusText: 'No Content' });
    await vi.waitFor(() => expect(close).toHaveBeenCalledWith(true));
  });

  it('shows the server message and keeps the reason', async () => {
    const { fixture, element, http, close, submit } = render();
    fixture.componentInstance['form'].setValue({ outcome: EnquiryStatus.Closed, reason: 'Moved away' });

    submit();
    http.expectOne(URL).flush(json({ errors: { status: ['The enquiry is already closed.'] } }), { status: 400, statusText: 'Bad Request' });

    await until(fixture, () => expect(element.textContent).toContain('The enquiry is already closed.'));
    expect(fixture.componentInstance['form'].controls.reason.value).toBe('Moved away');
    expect(close).not.toHaveBeenCalled();
  });
});
