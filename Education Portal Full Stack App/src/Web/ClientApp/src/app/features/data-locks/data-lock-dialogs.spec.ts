import { describe, expect, it, vi } from 'vitest';
import { expectCancelToAsk, renderFormDialog } from '../../shared/testing/form-test-helpers';
import { json, until } from '../../shared/testing/http-test-helpers';
import { DataLockSection } from '../../web-api-client';
import { DataLockCutoffDialog } from './data-lock-cutoff.dialog';
import { DataLockUnlockDialog } from './data-lock-unlock.dialog';
import { toDateKey } from './data-locks.logic';

const DAY = 24 * 60 * 60 * 1000;
const today = toDateKey(new Date());
const tomorrow = toDateKey(new Date(Date.now() + DAY));
const campus = { campusId: 'campus-1', campusName: 'North' };
const lockOf = (section: string, cutoff: string | null) => ({ section, cutoffDate: cutoff ? new Date(`${cutoff}T00:00:00Z`) : undefined, isUnlocked: false });
const sections = [lockOf('AdmissionsEnquiries', '2026-01-10'), lockOf('FeesBilling', null), lockOf('FeesCollection', '2026-02-01')];

describe('DataLockCutoffDialog', () => {
  const ofSection = () => renderFormDialog(DataLockCutoffDialog, { ...campus, sections, section: DataLockSection.AdmissionsEnquiries });
  const ofGroup = () => renderFormDialog(DataLockCutoffDialog, { ...campus, sections, section: null });

  it('names the section and saves today as its last closed day without a reason', async () => {
    const { fixture, http, element, form, submit, close } = ofSection();
    expect(element.textContent).toContain('Admissions: enquiries and follow-ups, North');
    expect(form.getRawValue().cutoffDate).toBe('2026-01-10');
    form.patchValue({ cutoffDate: today });

    submit();

    const put = http.expectOne({ method: 'PUT', url: '/api/DataLocks/cutoff' });
    expect(JSON.parse(put.request.body as string)).toEqual({ campusId: 'campus-1', section: 'AdmissionsEnquiries', cutoffDate: today });
    put.flush(null);
    await until(fixture, () => expect(close).toHaveBeenCalledWith(true));
  });

  it('locks a whole group to one date', () => {
    const { http, form, submit } = ofGroup();
    form.patchValue({ group: 'Fees', cutoffDate: '2026-02-01' });

    submit();

    const put = http.expectOne({ method: 'PUT', url: '/api/DataLocks/cutoff/group' });
    expect(JSON.parse(put.request.body as string)).toEqual({ campusId: 'campus-1', group: 'Fees', cutoffDate: '2026-02-01' });
  });

  it.each([
    ['no date', { cutoffDate: '' }, 'Choose the last closed day.'],
    ['a date in the future', { cutoffDate: tomorrow }, 'A cutoff date cannot be in the future.'],
    ['a date that moves back without a reason', { cutoffDate: '2026-01-09', reason: '  ' }, 'Give a reason for this change.'],
    ['a reason over the limit', { reason: 'x'.repeat(501) }, 'Give a reason for this change.'],
  ])('sends nothing for %s and says why', (_, wrong, message) => {
    const { http, form, submit, messages } = ofSection();
    form.patchValue(wrong);

    submit();

    expect(messages()).toEqual([message]);
    http.expectNone((r) => r.method === 'PUT');
  });

  it.each([
    ['no group', { cutoffDate: '2026-02-01' }, 'Choose a module group.'],
    ['one section of the group moving back', { group: 'Fees', cutoffDate: '2026-01-31' }, 'Give a reason for this change.'],
  ])('sends nothing for %s', (_, wrong, message) => {
    const { http, form, submit, messages } = ofGroup();
    form.patchValue(wrong);

    submit();

    expect(messages()).toEqual([message]);
    http.expectNone((r) => r.method === 'PUT');
  });

  it('moves the date back with a reason, and keeps what was typed when the server refuses', async () => {
    const { fixture, http, form, submit, messages, close } = ofSection();
    form.patchValue({ cutoffDate: '2025-12-01', reason: ' Parent appeal ' });

    submit();

    const put = http.expectOne('/api/DataLocks/cutoff');
    expect(JSON.parse(put.request.body as string).reason).toBe('Parent appeal');
    put.flush(json({ errors: { CutoffDate: ['The payroll of this month is closed.'] } }), { status: 400, statusText: 'Bad Request' });
    await until(fixture, () => expect(messages()).toEqual(['The payroll of this month is closed.']));
    expect(form.getRawValue().reason).toBe(' Parent appeal ');
    expect(close).not.toHaveBeenCalled();
  });

  it('asks before a typed change is lost', async () => {
    await expectCancelToAsk(ofSection());
  });
});

describe('DataLockUnlockDialog', () => {
  const render = () => renderFormDialog(DataLockUnlockDialog, { ...campus, section: DataLockSection.FeesBilling });

  it.each([1, 72])('opens the section for %i hours with its reason', async (hours) => {
    const { http, form, submit, close } = render();
    form.setValue({ hours, reason: ' Wrong amount ' });

    submit();

    const post = http.expectOne({ method: 'POST', url: '/api/DataLocks/unlock' });
    expect(JSON.parse(post.request.body as string)).toEqual({ campusId: 'campus-1', section: 'FeesBilling', reason: 'Wrong amount', durationHours: hours });
    post.flush(json('2099-01-01T00:00:00Z'));
    await vi.waitFor(() => expect(close).toHaveBeenCalledWith(true));
  });

  it.each([
    ['no reason', { reason: '  ' }, 'Give a reason for this change.'],
    ['0 hours', { hours: 0 }, 'A temporary unlock lasts from 1 to 72 hours.'],
    ['73 hours', { hours: 73 }, 'A temporary unlock lasts from 1 to 72 hours.'],
    ['part of an hour', { hours: 1.5 }, 'A temporary unlock lasts from 1 to 72 hours.'],
  ])('sends nothing for %s and says why', (_, wrong, message) => {
    const { http, form, submit, messages } = render();
    form.setValue({ hours: 24, reason: 'Correction', ...wrong });

    submit();

    expect(messages()).toEqual([message]);
    http.expectNone('/api/DataLocks/unlock');
  });
});
