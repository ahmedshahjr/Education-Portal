import { describe, expect, it, vi } from 'vitest';
import { json } from '../../shared/testing/http-test-helpers';
import { refusal, renderFormPage } from '../finance-shared/finance-test-helpers';
import { FeeScheduleFormPage } from './fee-schedule-form.page';
import { FEE_SCHEDULE_ACADEMIC_YEAR_MAX_LENGTH, FEE_SCHEDULE_MAX_DUE_DAY } from './fee-schedules.logic';

const tuition = { id: 'head-1', code: 'TUITION', name: 'Tuition', taxClassification: 'ZeroRated', isActive: true };
const retired = { ...tuition, id: 'head-2', code: 'OLD', isActive: false };
const schedule = {
  id: 'schedule-1', campusId: 'campus-1', academicYear: '2026-27', level: 'Class1', feeHeadId: 'head-2', feeHeadCode: 'OLD', amount: 1500,
  currencyCode: 'PKR', currencyDecimals: 2, dueDay: 10, lateFeePerDay: 5, lateFeeCap: 100, siblingDiscountPercent: 10,
};
const typed = { academicYear: '2026-27', feeHeadId: 'head-1', amount: 1500, dueDay: 10, lateFeePerDay: 5, lateFeeCap: 100, siblingDiscountPercent: 10 };

/** Opens the page to set a schedule, or to edit one, with the schedules the school already has. */
async function render({ edit = false, schedules = [schedule] }: { edit?: boolean; schedules?: object[] } = {}) {
  const view = renderFormPage(FeeScheduleFormPage, edit ? { scheduleId: 'schedule-1' } : {}, edit ? {} : { campusId: 'campus-1' });
  view.http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'Main campus' }]));
  view.http.expectOne('/api/FeeHeads').flush(json([tuition, retired]));
  view.http.expectOne('/api/FeeSchedules').flush(json(schedules));
  await vi.waitFor(() => expect(view.fixture.componentInstance['heads']().length).toBeGreaterThan(0));
  await view.fixture.whenStable();
  return view;
}

describe('FeeScheduleFormPage: set', () => {
  it('sets the schedule on the campus it was opened from and goes back to its list', async () => {
    const { fixture, http, form, submit, navigate } = await render();
    expect(fixture.componentInstance['heads']().map((head) => head.code)).toEqual(['TUITION']);

    form.patchValue(typed);
    form.markAsDirty();
    submit();

    const post = http.expectOne((r) => r.method === 'POST' && r.url === '/api/FeeSchedules');
    expect(JSON.parse(post.request.body as string)).toEqual({ campusId: 'campus-1', level: 'Class1', ...typed });
    post.flush(json('schedule-2'));
    await vi.waitFor(() => expect(navigate).toHaveBeenCalledWith(['/fees/schedules'], { queryParams: { campusId: 'campus-1' } }));
    expect(fixture.componentInstance.hasUnsavedChanges()).toBe(false);
  });

  it('refuses more decimals than the school currency has before any request is sent', async () => {
    const { http, form, submit } = await render({ schedules: [{ ...schedule, currencyCode: 'JPY', currencyDecimals: 0 }] });
    form.patchValue({ ...typed, amount: 10.5, lateFeePerDay: 0.5, lateFeeCap: 1.5 });

    await vi.waitFor(() => {
      form.controls['amount'].updateValueAndValidity();
      expect(form.controls['amount'].hasError('decimals')).toBe(true);
    });
    submit();

    expect(['lateFeePerDay', 'lateFeeCap'].map((name) => form.get(name)?.hasError('decimals'))).toEqual([true, true]);
    http.expectNone((r) => r.method === 'POST');
  });

  it.each([
    ['campusId', ''],
    ['academicYear', ''],
    ['academicYear', 'x'.repeat(FEE_SCHEDULE_ACADEMIC_YEAR_MAX_LENGTH + 1)],
    ['feeHeadId', ''],
    ['amount', -1],
    ['dueDay', 0],
    ['dueDay', FEE_SCHEDULE_MAX_DUE_DAY + 1],
    ['lateFeePerDay', -1],
    ['lateFeeCap', -1],
    ['siblingDiscountPercent', 101],
  ])('refuses %s = "%s" before any request is sent', async (field, value) => {
    const { http, element, form, submit } = await render();
    form.patchValue({ ...typed, [field]: value });

    submit();

    expect(form.get(field)?.invalid).toBe(true);
    expect(element.querySelectorAll('mat-error')).toHaveLength(1);
    http.expectNone((r) => r.method === 'POST');
  });

  it('shows why the server refused the schedule and keeps what was typed', async () => {
    const { http, form, submit, shows, navigate } = await render();
    form.patchValue(typed);
    submit();

    http.expectOne((r) => r.method === 'POST').flush(...refusal('This grade already has a schedule for the fee head.'));

    await shows('This grade already has a schedule for the fee head.');
    expect(form.value).toEqual(expect.objectContaining(typed));
    expect(navigate).not.toHaveBeenCalled();
  });

  it('counts a typed value as an unsaved change', async () => {
    const { fixture, form } = await render();
    expect(fixture.componentInstance.hasUnsavedChanges()).toBe(false);

    form.markAsDirty();

    expect(fixture.componentInstance.hasUnsavedChanges()).toBe(true);
  });
});

describe('FeeScheduleFormPage: edit', () => {
  it('edits the amounts only, and still names a fee head that is no longer active', async () => {
    const { fixture, http, form, submit, navigate } = await render({ edit: true });
    await vi.waitFor(() => expect(form.controls['amount'].value).toBe(1500));
    expect(fixture.componentInstance['heads']().map((head) => head.code)).toEqual(['TUITION', 'OLD']);
    expect(['campusId', 'academicYear', 'level', 'feeHeadId'].filter((name) => form.get(name)?.enabled)).toEqual([]);

    form.patchValue({ amount: 1800 });
    submit();

    const update = http.expectOne('/api/FeeSchedules/schedule-1');
    expect(update.request.method).toBe('PUT');
    expect(JSON.parse(update.request.body as string)).toEqual({
      scheduleId: 'schedule-1', amount: 1800, dueDay: 10, lateFeePerDay: 5, lateFeeCap: 100, siblingDiscountPercent: 10,
    });
    update.flush(null);
    await vi.waitFor(() => expect(navigate).toHaveBeenCalledWith(['/fees/schedules'], { queryParams: { campusId: 'campus-1' } }));
  });

  it('says when the schedule is not there and saves nothing', async () => {
    const { http, submit, shows } = await render({ edit: true, schedules: [] });

    await shows('This fee schedule was not found.');
    submit();

    http.expectNone((r) => r.method === 'PUT');
  });
});
