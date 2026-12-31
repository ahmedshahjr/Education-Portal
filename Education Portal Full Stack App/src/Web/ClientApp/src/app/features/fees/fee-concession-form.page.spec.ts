import { describe, expect, it, vi } from 'vitest';
import { json } from '../../shared/testing/http-test-helpers';
import { FeeDiscountType } from '../../web-api-client';
import { refusal, renderFormPage } from '../finance-shared/finance-test-helpers';
import { FeeConcessionFormPage } from './fee-concession-form.page';
import { CONCESSION_REASON_MAX_LENGTH } from './fee-concessions.logic';

const typed = {
  studentId: 'student-1',
  value: 10,
  reason: 'Second child',
  academicYear: '2026-27',
  validFrom: new Date(2026, 3, 1),
  validTo: new Date(2027, 2, 31),
  feeHeadIds: ['head-1'],
};
const student = { id: 'student-1', firstName: 'Ali', lastName: 'Khan', classApplied: 'Class 3' };

/** Opens the page from the concessions of one campus, with its students and the fee heads loaded. */
async function render() {
  const view = renderFormPage(FeeConcessionFormPage, {}, { campusId: 'campus-1' });
  view.http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'Main campus' }, { id: 'campus-2', name: 'North campus' }]));
  view.http.expectOne('/api/FeeHeads').flush(json([{ id: 'head-1', code: 'TUITION', name: 'Tuition', taxClassification: 'ZeroRated', isActive: true }]));
  view.http.expectOne('/api/Students?campusId=campus-1').flush(json([student]));
  await vi.waitFor(() => expect(view.fixture.componentInstance['studentOptions']()).toHaveLength(1));
  return view;
}

describe('FeeConcessionFormPage (integration)', () => {
  it('sends the proposal with the fee heads it names and goes back to the campus', async () => {
    const { fixture, http, form, submit, navigate } = await render();
    form.patchValue(typed);
    form.markAsDirty();
    submit();

    const post = http.expectOne((r) => r.method === 'POST' && r.url === '/api/FeeConcessions');
    expect(JSON.parse(post.request.body as string)).toEqual(
      expect.objectContaining({ campusId: 'campus-1', studentId: 'student-1', kind: 'Merit', discountType: 'Percent', value: 10, feeHeadIds: ['head-1'], academicYear: '2026-27' }),
    );
    post.flush(json('concession-3'));
    await vi.waitFor(() => expect(navigate).toHaveBeenCalledWith(['/fees/concessions'], { queryParams: { campusId: 'campus-1' } }));
    expect(fixture.componentInstance.hasUnsavedChanges()).toBe(false);
  });

  it.each([
    ['studentId', ''],
    ['value', 0],
    ['value', 101],
    ['academicYear', ''],
    ['academicYear', '2026-2027X'],
    ['validFrom', null],
    ['validTo', null],
    ['validTo', new Date(2026, 2, 31)],
    ['reason', ''],
    ['reason', 'X'.repeat(CONCESSION_REASON_MAX_LENGTH + 1)],
  ])('refuses %s = "%s" before any request is sent', async (field, value) => {
    const { http, element, form, submit } = await render();
    form.patchValue({ ...typed, [field]: value });

    submit();

    expect(form.get(field)?.invalid).toBe(true);
    expect(element.querySelectorAll('mat-error')).toHaveLength(1);
    http.expectNone((r) => r.method === 'POST');
  });

  it('limits a percentage to 100 but not an amount', async () => {
    const { form } = await render();
    form.patchValue({ ...typed, value: 500 });
    expect(form.controls['value'].hasError('percent')).toBe(true);

    form.controls['discountType'].setValue(FeeDiscountType.Amount);

    expect(form.controls['value'].valid).toBe(true);
  });

  it('lists the students of the campus chosen last and clears the student of the one before', async () => {
    const { fixture, http, form } = await render();
    form.patchValue(typed);

    form.controls['campusId'].setValue('campus-2');

    expect(form.controls['studentId'].value).toBe('');
    http.expectOne('/api/Students?campusId=campus-2').flush(json([]));
    await vi.waitFor(() => expect(fixture.componentInstance['studentOptions']()).toEqual([]));
  });

  it('shows why the server refused the proposal and keeps what was typed', async () => {
    const { fixture, http, form, submit, shows, navigate } = await render();
    form.patchValue(typed);
    form.markAsDirty();
    submit();

    http.expectOne((r) => r.method === 'POST').flush(...refusal('The student already has this concession.'));

    await shows('The student already has this concession.');
    expect(form.value).toEqual(expect.objectContaining(typed));
    expect(fixture.componentInstance.hasUnsavedChanges()).toBe(true);
    expect(navigate).not.toHaveBeenCalled();
  });
});
