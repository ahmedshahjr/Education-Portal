import { Type } from '@angular/core';
import { describe, expect, it, vi } from 'vitest';
import { json, until } from '../../../shared/testing/http-test-helpers';
import { renderDialog } from '../../../shared/testing/render-dialog';
import { AdmissionEnquiryDto, EnquiryAssessmentDto, EnquiryOfficerDto } from '../../../web-api-client';
import { EnquiryAssessmentDialog } from './enquiry-assessment.dialog';
import { EnquiryFollowUpDialog } from './enquiry-follow-up.dialog';
import { EnquiryOfficerDialog } from './enquiry-officer.dialog';
import { EnquiryResultDialog } from './enquiry-result.dialog';
import { EnquiryVisitDialog } from './enquiry-visit.dialog';

const ENQUIRY = '/api/Admissions/enquiries/e-1';
const RESULT = '/api/Admissions/assessments/a-1/result';
const enquiry = AdmissionEnquiryDto.fromJS({ id: 'e-1', campusId: 'campus-1', childName: 'Ali Khan' });
const officerData = { enquiry, officers: [EnquiryOfficerDto.fromJS({ id: 'staff-1', name: 'Hina Ali' })] };
const resultData = { childName: 'Ali Khan', assessment: EnquiryAssessmentDto.fromJS({ id: 'a-1', kind: 'Test', maxMarks: 50 }) };
const at = '2027-01-05T10:00';
const utc = new Date(at).toISOString();

/** Each dialog of the enquiry's page: what is typed, where it goes and what is sent. */
const dialogs: [string, Type<unknown>, unknown, Record<string, unknown>, string, string, object][] = [
  ['officer', EnquiryOfficerDialog, officerData, { officerId: 'staff-1' }, 'PUT', `${ENQUIRY}/officer`, { enquiryId: 'e-1', officerId: 'staff-1' }],
  ['follow-up', EnquiryFollowUpDialog, enquiry, { kind: 'Email', note: ' Sent the prospectus ', scheduledFor: at }, 'POST', `${ENQUIRY}/follow-ups`, { enquiryId: 'e-1', kind: 'Email', note: 'Sent the prospectus', scheduledFor: utc }],
  ['visit', EnquiryVisitDialog, enquiry, { scheduledAt: at }, 'POST', `${ENQUIRY}/visits`, { enquiryId: 'e-1', campusId: 'campus-1', scheduledAt: utc }],
  ['assessment', EnquiryAssessmentDialog, enquiry, { kind: 'Interview', scheduledAt: at, maxMarks: 20 }, 'POST', `${ENQUIRY}/assessments`, { enquiryId: 'e-1', kind: 'Interview', scheduledAt: utc, maxMarks: 20 }],
  ['result', EnquiryResultDialog, resultData, { score: 50, remarks: ' Calm ' }, 'POST', RESULT, { assessmentId: 'a-1', score: 50, interviewerRemarks: 'Calm' }],
];

type AnyForm = { form: { setValue: (value: unknown) => void; patchValue: (value: unknown) => void; getRawValue: () => unknown } };
const formOf = (component: unknown) => (component as AnyForm).form;

describe('the dialogs of an admission enquiry (integration)', () => {
  it.each(dialogs)('sends the %s and closes', async (_name, dialog, data, value, method, url, body) => {
    const { fixture, element, http, close, submit } = renderDialog(dialog, data);
    expect(element.textContent).toContain('Ali Khan');
    formOf(fixture.componentInstance).setValue(value);

    submit();

    const request = http.expectOne({ method, url });
    expect(JSON.parse(request.request.body as string)).toEqual(body);
    request.flush(json(null));
    await vi.waitFor(() => expect(close).toHaveBeenCalledWith(true));
  });

  it.each(dialogs)('shows why the server refuses the %s and keeps what was typed', async (_name, dialog, data, value, _method, url) => {
    const { fixture, element, http, close, submit } = renderDialog(dialog, data);
    formOf(fixture.componentInstance).setValue(value);

    submit();
    http.expectOne(url).flush(json({ errors: { enquiryId: ['The enquiry is finished.'] } }), { status: 400, statusText: 'Bad Request' });

    await until(fixture, () => expect(element.textContent).toContain('The enquiry is finished.'));
    expect(formOf(fixture.componentInstance).getRawValue()).toEqual(value);
    expect(close).not.toHaveBeenCalled();
  });

  it.each<[string, Type<unknown>, unknown, Record<string, unknown>, string]>([
    ['no officer', EnquiryOfficerDialog, officerData, {}, 'Choose a staff member.'],
    ['a follow-up without a note', EnquiryFollowUpDialog, enquiry, {}, 'Write a note.'],
    ['a follow-up note of spaces', EnquiryFollowUpDialog, enquiry, { note: '  ' }, 'Write a note.'],
    ['a visit without a time', EnquiryVisitDialog, enquiry, {}, 'Choose a date and time.'],
    ['an assessment without a time', EnquiryAssessmentDialog, enquiry, {}, 'Choose a date and time.'],
    ['an assessment of 0 marks', EnquiryAssessmentDialog, enquiry, { scheduledAt: at, maxMarks: 0 }, 'Enter a number above 0.'],
    ['a score above the maximum marks', EnquiryResultDialog, resultData, { score: 60 }, 'The score cannot be more than the maximum marks.'],
    ['a score below 0', EnquiryResultDialog, resultData, { score: -1 }, 'Enter a score of 0 or more.'],
    ['no score', EnquiryResultDialog, resultData, { score: null }, 'Enter a score of 0 or more.'],
  ])('does not send %s', (_case, dialog, data, change, message) => {
    const { fixture, element, http, submit } = renderDialog(dialog, data);
    formOf(fixture.componentInstance).patchValue(change);

    submit();

    expect(element.textContent).toContain(message);
    http.expectNone(() => true);
  });
});
