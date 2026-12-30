import { NEVER, throwError } from 'rxjs';
import { describe, expect, it, vi } from 'vitest';
import { expectCancelToAsk, renderFormDialog } from '../../shared/testing/form-test-helpers';
import { json } from '../../shared/testing/http-test-helpers';
import { ExamPaperFormDialog } from './exam-paper-form.dialog';
import { ExamReasonData, ExamReasonDialog } from './exam-reason.dialog';
import { ExamTermFormData, ExamTermFormDialog } from './exam-term-form.dialog';

const TERM = '0190f3a0-0000-7000-8000-000000000101';
const CAMPUS = '0190f3a0-0000-7000-8000-000000000103';
const SCALE = '0190f3a0-0000-7000-8000-000000000104';
const COURSE = '0190f3a0-0000-7000-8000-000000000105';
const refused = { status: 400, statusText: 'Bad Request' };
const required = 'This field is required.';

describe('ExamTermFormDialog', () => {
  const data: ExamTermFormData = { campuses: [{ id: CAMPUS, name: 'Main campus' }], scales: [{ id: SCALE, name: 'Standard' }], campusId: CAMPUS };
  const typed = { name: ' Final ', academicYear: ' 2026-2027 ', campusId: CAMPUS, gradingScaleId: SCALE };

  it('adds a term, starting with the campus of the list', async () => {
    const { http, form, submit, close } = renderFormDialog(ExamTermFormDialog, data);
    expect(form.getRawValue().campusId).toBe(CAMPUS);
    form.setValue(typed);

    submit();

    const request = http.expectOne({ method: 'POST', url: '/api/ExamTerms' });
    expect(JSON.parse(request.request.body as string)).toEqual({ name: 'Final', academicYear: '2026-2027', campusId: CAMPUS, gradingScaleId: SCALE });
    request.flush(json(TERM));
    await vi.waitFor(() => expect(close).toHaveBeenCalledWith(true));
  });

  it.each(['name', 'academicYear', 'campusId', 'gradingScaleId'])('does not send a new term without %s', (field) => {
    const { http, form, submit, messages } = renderFormDialog(ExamTermFormDialog, data);
    form.setValue({ ...typed, [field]: '' });

    submit();

    http.expectNone((r) => r.method === 'POST');
    expect(messages()).toEqual([required]);
  });

  it('shows why the server refused the term and keeps what was typed', async () => {
    const { fixture, http, form, submit, messages, close } = renderFormDialog(ExamTermFormDialog, data);
    form.setValue(typed);
    submit();

    http.expectOne((r) => r.method === 'POST').flush(json({ errors: { Name: ['The campus has this term.'] } }), refused);

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(messages()).toEqual(['The campus has this term.']);
    });
    expect(form.getRawValue()).toEqual(typed);
    expect(close).not.toHaveBeenCalled();
  });

  it('asks before Cancel loses typed changes', async () => {
    await expectCancelToAsk(renderFormDialog(ExamTermFormDialog, data));
  });
});

describe('ExamPaperFormDialog', () => {
  const data = { examTermId: TERM };
  const typed = { courseId: COURSE, paperDate: new Date(2026, 11, 10), maximumMarks: 80, passingMarks: 30, weight: 50 };
  const passing = 'The passing marks must be from 0 up to the maximum marks.';

  it('adds a paper with its date as a calendar day', async () => {
    const { http, form, submit, close } = renderFormDialog(ExamPaperFormDialog, data);
    form.setValue(typed);

    submit();

    const request = http.expectOne({ method: 'POST', url: '/api/ExamTerms/papers' });
    expect(request.request.body).toEqual({ examTermId: TERM, ...typed, paperDate: '2026-12-10' });
    request.flush(COURSE);
    await vi.waitFor(() => expect(close).toHaveBeenCalledWith(true));
  });

  it.each([
    ['no course', { courseId: '' }, required],
    ['no date', { paperDate: null }, required],
    ['a maximum of 0', { maximumMarks: 0 }, 'The maximum marks must be above zero.'],
    ['no passing marks', { passingMarks: null }, passing],
    ['passing marks below 0', { passingMarks: -1 }, passing],
    ['passing marks above the maximum', { passingMarks: 81 }, passing],
    ['a weight below 0', { weight: -1 }, 'The weight must be from 0 to 100.'],
    ['a weight over 100', { weight: 101 }, 'The weight must be from 0 to 100.'],
  ])('sends nothing for %s and says why', (_, wrong, message) => {
    const { http, form, submit, messages } = renderFormDialog(ExamPaperFormDialog, data);
    form.setValue({ ...typed, ...wrong });

    submit();

    http.expectNone((r) => r.method === 'POST');
    expect(messages()).toEqual([message]);
  });

  it('takes passing marks from 0 up to the maximum itself', () => {
    const { form } = renderFormDialog(ExamPaperFormDialog, data);

    form.setValue({ ...typed, passingMarks: 0 });
    expect(form.valid).toBe(true);
    form.patchValue({ passingMarks: 80 });
    expect(form.valid).toBe(true);
  });

  // This one call goes through HttpClient, not the generated client, so `problemMessages` has no server text to show.
  it('says that the server refused the paper and keeps what was typed', async () => {
    const { fixture, http, form, submit, messages, close } = renderFormDialog(ExamPaperFormDialog, data);
    form.setValue(typed);
    submit();

    http.expectOne((r) => r.method === 'POST').flush({ errors: { CourseId: ['The term has a paper of this course.'] } }, refused);

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(messages()).toEqual(['Something went wrong. Try again in a moment.']);
    });
    expect(form.getRawValue()).toEqual(typed);
    expect(close).not.toHaveBeenCalled();
  });

  it('asks before Cancel loses typed changes', async () => {
    await expectCancelToAsk(renderFormDialog(ExamPaperFormDialog, data));
  });
});

describe('ExamReasonDialog', () => {
  const data = (send: ExamReasonData['send']): ExamReasonData => ({ heading: 'Take results back', hint: 'Hidden again.', label: 'Reason', required: 'Enter the reason.', send });

  it('takes a reason of 500 characters and no more', () => {
    const { form } = renderFormDialog(ExamReasonDialog, data(() => NEVER));

    form.setValue({ reason: 'a'.repeat(500) });
    expect(form.valid).toBe(true);
    form.setValue({ reason: 'a'.repeat(501) });
    expect(form.valid).toBe(false);
  });

  it('stays open with the reason when the server refuses the step', () => {
    const { fixture, form, submit, messages, close } = renderFormDialog(
      ExamReasonDialog,
      data(() => throwError(() => ({ status: 400, response: JSON.stringify({ errors: { Reason: ['The results are not published.'] } }) })))
    );
    form.setValue({ reason: 'Wrong total' });

    submit();
    fixture.detectChanges();

    expect(messages()).toHaveLength(1);
    expect(form.getRawValue().reason).toBe('Wrong total');
    expect(close).not.toHaveBeenCalled();
  });

  it('asks before Cancel loses a typed reason', async () => {
    await expectCancelToAsk(renderFormDialog(ExamReasonDialog, data(() => NEVER)));
  });
});
