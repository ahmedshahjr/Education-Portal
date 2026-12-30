import { FormArray } from '@angular/forms';
import { describe, expect, it, vi } from 'vitest';
import { expectCancelToAsk, expectFormRoute, renderFormDialog, renderFormPage } from '../../shared/testing/form-test-helpers';
import { buttonWithText, json } from '../../shared/testing/http-test-helpers';
import { AccessRight, ModuleCode } from '../../web-api-client';
import { AssessmentFormDialog } from './assessment-form.dialog';
import { GradingScaleFormPage } from './grading-scale-form.page';
import { ScoreFormData, ScoreFormDialog } from './score-form.dialog';

const COURSE = '0190f3a0-0000-7000-8000-000000000001';
const STUDENT = '0190f3a0-0000-7000-8000-000000000002';
const ASSESSMENT = '0190f3a0-0000-7000-8000-000000000003';
const refused = { status: 400, statusText: 'Bad Request' };
const required = 'This field is required.';

describe('AssessmentFormDialog', () => {
  const data = { courseId: COURSE };
  const typed = { name: ' Final ', weight: 60, maximumScore: 100 };

  it('adds an assessment to the course', async () => {
    const { http, form, submit, close } = renderFormDialog(AssessmentFormDialog, data);
    form.setValue(typed);

    submit();

    const request = http.expectOne({ method: 'POST', url: '/api/Assessments' });
    expect(JSON.parse(request.request.body as string)).toEqual({ courseId: COURSE, name: 'Final', weight: 60, maximumScore: 100 });
    request.flush(json('a2'));
    await vi.waitFor(() => expect(close).toHaveBeenCalledWith(true));
  });

  it.each([
    ['no name', { name: '' }, required],
    ['a weight below 0', { weight: -1 }, 'Enter a weight from 0 to 100.'],
    ['a weight over 100', { weight: 101 }, 'Enter a weight from 0 to 100.'],
    ['a maximum of 0', { maximumScore: 0 }, 'The maximum score must be above 0.'],
  ])('sends nothing for %s and says why', (_, wrong, message) => {
    const { http, form, submit, messages } = renderFormDialog(AssessmentFormDialog, data);
    form.setValue({ ...typed, ...wrong });

    submit();

    http.expectNone((r) => r.method === 'POST');
    expect(messages()).toEqual([message]);
  });

  it('takes a weight of 0 and of 100', () => {
    const { form } = renderFormDialog(AssessmentFormDialog, data);

    form.setValue({ ...typed, weight: 0 });
    expect(form.valid).toBe(true);
    form.patchValue({ weight: 100 });
    expect(form.valid).toBe(true);
  });

  it('shows why the server refused the assessment and keeps what was typed', async () => {
    const { fixture, http, form, submit, messages, close } = renderFormDialog(AssessmentFormDialog, data);
    form.setValue(typed);
    submit();

    http.expectOne({ method: 'POST', url: '/api/Assessments' }).flush(json({ errors: { Weight: ['The weights add up to more than 100.'] } }), refused);

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(messages()).toEqual(['The weights add up to more than 100.']);
    });
    expect(form.getRawValue()).toEqual(typed);
    expect(close).not.toHaveBeenCalled();
  });

  it('asks before Cancel loses typed changes', async () => {
    await expectCancelToAsk(renderFormDialog(AssessmentFormDialog, data));
  });
});

describe('ScoreFormDialog', () => {
  const data: ScoreFormData = { assessments: [{ id: ASSESSMENT, name: 'Midterm', weight: 40, maximumScore: 50 } as ScoreFormData['assessments'][number]], assessmentId: '' };

  it('records a score for a student and shows what it is worth in percent', async () => {
    const { fixture, element, http, form, submit, close } = renderFormDialog(ScoreFormDialog, data);
    form.setValue({ assessmentId: ASSESSMENT, studentId: STUDENT, value: 25 });
    fixture.detectChanges();
    expect(element.textContent).toContain('50%');

    submit();

    const request = http.expectOne((r) => r.url.startsWith('/api/Scores') && r.method === 'PUT');
    expect(request.request.url).toContain(ASSESSMENT);
    expect(request.request.url).toContain(STUDENT);
    expect(JSON.parse(request.request.body as string)).toEqual({ value: 25 });
    request.flush(null, { status: 204, statusText: 'No Content' });
    await vi.waitFor(() => expect(close).toHaveBeenCalledWith(ASSESSMENT));
  });

  it('shows a score as a percent of the maximum, the full maximum as 100%', () => {
    const { fixture, element, form } = renderFormDialog(ScoreFormDialog, { ...data, assessmentId: ASSESSMENT });

    form.patchValue({ value: 1 });
    fixture.detectChanges();
    expect(element.textContent).toContain('2%');
    form.patchValue({ value: 50 });
    fixture.detectChanges();
    expect(element.textContent).toContain('100%');
  });

  it.each([
    ['no assessment', { assessmentId: '' }, required],
    ['no student', { studentId: '' }, required],
    ['a score below 0', { value: -1 }, 'Enter a score of 0 or more.'],
  ])('sends nothing for %s and says why', (_, wrong, message) => {
    const { http, form, submit, messages } = renderFormDialog(ScoreFormDialog, data);
    form.setValue({ assessmentId: ASSESSMENT, studentId: STUDENT, value: 25, ...wrong });

    submit();

    http.expectNone((r) => r.method === 'PUT');
    expect(messages()).toEqual([message]);
  });

  it('shows why the server refused the score and keeps what was typed', async () => {
    const { fixture, http, form, submit, messages, close } = renderFormDialog(ScoreFormDialog, data);
    form.setValue({ assessmentId: ASSESSMENT, studentId: STUDENT, value: 51 });
    submit();

    http.expectOne((r) => r.method === 'PUT').flush(json({ errors: { Value: ['The score is above the maximum.'] } }), refused);

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(messages()).toEqual(['The score is above the maximum.']);
    });
    expect(form.getRawValue().value).toBe(51);
    expect(close).not.toHaveBeenCalled();
  });

  it('asks before Cancel loses typed changes', async () => {
    await expectCancelToAsk(renderFormDialog(ScoreFormDialog, data));
  });
});

describe('GradingScaleFormPage', () => {
  const band = { minPercent: 0, maxPercent: 100, letter: ' P ', points: null };

  it('saves a scale with one band and goes back to the scales', async () => {
    const { fixture, http, form, submit, navigate } = renderFormPage(GradingScaleFormPage);
    form.setValue({ name: ' Simple ', bands: [band] });
    form.markAsDirty();
    expect(fixture.componentInstance.hasUnsavedChanges()).toBe(true);

    submit();

    const request = http.expectOne({ method: 'POST', url: '/api/GradingScales' });
    expect(JSON.parse(request.request.body as string)).toMatchObject({ name: 'Simple', bands: [{ minPercent: 0, maxPercent: 100, letter: 'P', points: null }] });
    request.flush(json('s2'));
    await vi.waitFor(() => expect(navigate).toHaveBeenCalledWith(['/exams'], { queryParams: { tab: 'scales' } }));
    expect(fixture.componentInstance.hasUnsavedChanges()).toBe(false);
  });

  it('refuses two bands that share a percent, and takes them once one is removed', () => {
    const { fixture, element, http, form, submit, messages } = renderFormPage(GradingScaleFormPage);
    buttonWithText(element, 'Add band')!.click();
    fixture.detectChanges();
    expect(form.dirty).toBe(true);
    form.setValue({ name: 'Broken', bands: [band, { ...band, letter: 'B' }] });

    submit();
    // Both bands cover 0-100, so they overlap.
    http.expectNone((r) => r.method === 'POST');
    expect(messages()).toEqual(['Each band must end at or after where it starts, and bands cannot share a percent.']);

    element.querySelector<HTMLButtonElement>('button[aria-label="Remove band 2"]')!.click();
    submit();
    http.expectOne({ method: 'POST', url: '/api/GradingScales' });
  });

  it('keeps the last band', () => {
    const { element, form } = renderFormPage(GradingScaleFormPage);

    expect(element.querySelector<HTMLButtonElement>('button[aria-label="Remove band 1"]')!.disabled).toBe(true);
    expect((form.controls['bands'] as FormArray).length).toBe(1);
  });

  it.each([
    ['no name', { name: '' }, {}, required],
    ['no letter', {}, { letter: '' }, required],
    ['a percent below 0', {}, { minPercent: -1 }, 'Enter 0 to 100.'],
    ['a percent over 100', {}, { maxPercent: 101 }, 'Enter 0 to 100.'],
    ['points below 0', {}, { points: -1 }, 'Enter 0 or more.'],
    ['a band that ends before it starts', {}, { minPercent: 50, maxPercent: 49 }, 'Each band must end at or after where it starts, and bands cannot share a percent.'],
  ])('sends nothing for %s and says why', (_, wrong, wrongBand, message) => {
    const { http, form, submit, messages } = renderFormPage(GradingScaleFormPage);
    form.setValue({ name: 'Simple', ...wrong, bands: [{ ...band, ...wrongBand }] });

    submit();

    http.expectNone((r) => r.method === 'POST');
    expect(messages()).toEqual([message]);
  });

  it('shows why the server refused the scale and keeps what was typed', async () => {
    const { fixture, http, form, submit, messages, navigate } = renderFormPage(GradingScaleFormPage);
    form.setValue({ name: 'Simple', bands: [{ ...band, maxPercent: 50 }] });
    submit();

    http.expectOne({ method: 'POST', url: '/api/GradingScales' }).flush(json({ errors: { Bands: ['The bands leave a gap.'] } }), refused);

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(messages()).toEqual(['The bands leave a gap.']);
    });
    expect(form.getRawValue().name).toBe('Simple');
    expect(navigate).not.toHaveBeenCalled();
  });

  it('needs the Exams module and the Create right, and asks before typed changes are lost', async () => {
    await expectFormRoute('exams/grading-scales/new', ModuleCode.Exams, AccessRight.Create);
  });
});
