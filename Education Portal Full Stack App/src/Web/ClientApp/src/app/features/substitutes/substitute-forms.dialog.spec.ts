import { describe, expect, it, vi } from 'vitest';
import { expectCancelToAsk, renderFormDialog } from '../../shared/testing/form-test-helpers';
import { json } from '../../shared/testing/http-test-helpers';
import { SubstitutionPeriodDto } from '../../web-api-client';
import { AssignSubstituteDialog } from './assign-substitute.dialog';
import { CancelSubstituteDialog } from './cancel-substitute.dialog';

const LESSON = '0190f3a0-0000-7000-8000-000000000010';
const CANDIDATE = '0190f3a0-0000-7000-8000-000000000013';
const ASSIGNMENT = '0190f3a0-0000-7000-8000-000000000014';
const refused = { status: 400, statusText: 'Bad Request' };
const lesson = SubstitutionPeriodDto.fromJS({
  slotId: LESSON, date: '2026-12-28', day: 'Monday', start: '09:00:00', end: '10:00:00', courseName: 'Math', status: 'Covered', assignmentId: ASSIGNMENT,
});

describe('AssignSubstituteDialog', () => {
  function render(candidates: unknown[] = [{ id: CANDIDATE, name: 'Hina Teacher', weeklyPeriods: 3 }]) {
    const dialog = renderFormDialog(AssignSubstituteDialog, lesson);
    const request = dialog.http.expectOne((r) => r.url === '/api/Substitutes/candidates');
    expect(request.request.params.get('slotId')).toBe(LESSON);
    expect(request.request.params.get('date')).toBe('2026-12-28');
    request.flush(candidates);
    dialog.fixture.detectChanges();
    return dialog;
  }

  it('offers the free teachers with their lessons a week, and assigns the chosen one for that date', async () => {
    const { fixture, element, http, form, submit, close } = render();
    expect(element.textContent).toContain('Math, 2026-12-28, 09:00 - 10:00');
    element.querySelector<HTMLElement>('mat-select')!.click();
    fixture.detectChanges();
    expect(document.querySelector('mat-option')!.textContent).toMatch(/Hina Teacher · 3\s+lessons a week/);
    form.setValue({ substituteId: CANDIDATE });

    submit();

    const request = http.expectOne((r) => r.url === '/api/Substitutes' && r.method === 'POST');
    expect(JSON.parse(request.request.body as string)).toEqual({ slotId: LESSON, date: '2026-12-28', substituteId: CANDIDATE });
    request.flush(json(ASSIGNMENT));
    await vi.waitFor(() => expect(close).toHaveBeenCalledWith(true));
  });

  it('says when no teacher is free, and sends nothing', () => {
    const { element, http, submit, messages } = render([]);
    expect(element.textContent).toContain('No substitute-eligible teacher is free at this time.');

    submit();

    http.expectNone((r) => r.method === 'POST');
    expect(messages()).toEqual(['This field is required.']);
  });

  it('shows why the server refused the teacher and keeps the choice', async () => {
    const { fixture, http, form, submit, messages, close } = render();
    form.setValue({ substituteId: CANDIDATE });
    submit();

    http.expectOne((r) => r.method === 'POST').flush(json({ errors: { SubstituteId: ['The teacher is not free any more.'] } }), refused);

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(messages()).toEqual(['The teacher is not free any more.']);
    });
    expect(form.getRawValue().substituteId).toBe(CANDIDATE);
    expect(close).not.toHaveBeenCalled();
  });
});

describe('CancelSubstituteDialog', () => {
  it('cancels a substitute with a reason', async () => {
    const { http, form, submit, close } = renderFormDialog(CancelSubstituteDialog, lesson);
    form.setValue({ reason: ' Substitute fell ill. ' });

    submit();

    const request = http.expectOne((r) => r.url === `/api/Substitutes/${ASSIGNMENT}/cancel` && r.method === 'POST');
    expect(JSON.parse(request.request.body as string)).toEqual(expect.objectContaining({ reason: 'Substitute fell ill.' }));
    request.flush(new Blob([]), { status: 204, statusText: 'No Content' });
    await vi.waitFor(() => expect(close).toHaveBeenCalledWith(true));
  });

  it.each([['no reason', ''], ['a blank reason', '   ']])('sends nothing for %s and says why', (_, reason) => {
    const { http, form, submit, messages } = renderFormDialog(CancelSubstituteDialog, lesson);
    form.setValue({ reason });

    submit();

    http.expectNone((r) => r.method === 'POST');
    expect(messages()).toEqual(['This field is required.']);
  });

  it('takes a reason of 500 characters and no more', () => {
    const { form } = renderFormDialog(CancelSubstituteDialog, lesson);

    form.setValue({ reason: 'a'.repeat(500) });
    expect(form.valid).toBe(true);
    form.setValue({ reason: 'a'.repeat(501) });
    expect(form.valid).toBe(false);
  });

  it('shows why the server refused the step and keeps the reason', async () => {
    const { fixture, http, form, submit, messages, close } = renderFormDialog(CancelSubstituteDialog, lesson);
    form.setValue({ reason: 'Ill' });
    submit();

    http.expectOne((r) => r.method === 'POST').flush(json({ errors: { Id: ['It is cancelled already.'] } }), refused);

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(messages()).toEqual(['It is cancelled already.']);
    });
    expect(form.getRawValue().reason).toBe('Ill');
    expect(close).not.toHaveBeenCalled();
  });

  it('asks before the back step loses a typed reason', async () => {
    await expectCancelToAsk(renderFormDialog(CancelSubstituteDialog, lesson));
  });
});
