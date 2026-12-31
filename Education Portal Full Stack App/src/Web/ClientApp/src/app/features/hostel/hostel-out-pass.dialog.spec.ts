import { describe, expect, it } from 'vitest';
import { expectCancelToAsk, renderFormDialog } from '../../shared/testing/form-test-helpers';
import { json, until } from '../../shared/testing/http-test-helpers';
import { HostelOutPassData, HostelOutPassDialog } from './hostel-out-pass.dialog';

const CAMPUS = '0190f3a0-0000-7000-8000-000000000003';
const STUDENT = '0190f3a0-0000-7000-8000-000000000020';
const COLLECTING = '0190f3a0-0000-7000-8000-000000000021';
const data: HostelOutPassData = { campusId: CAMPUS, students: [{ id: STUDENT, name: 'Ali Khan' }] };
const filled = { studentId: STUDENT, guardianId: COLLECTING, reason: 'Doctor visit', outAt: '2026-12-26T08:00', expectedReturnAt: '2026-12-26T18:00' };

const guardian = (guardianId: string, name: string, canCollectStudent: boolean) => ({
  guardianId,
  name,
  phone: null,
  hasLegalCustody: true,
  canCollectStudent,
  receivesAcademicNotices: true,
  receivesFinancialNotices: false,
});

const open = () => renderFormDialog(HostelOutPassDialog, data);

describe('HostelOutPassDialog', () => {
  it('offers only the guardians who may collect the boarder', async () => {
    const { fixture, http } = open();

    fixture.componentInstance.onStudentPicked(STUDENT);
    const guardians = [guardian(COLLECTING, 'Sara Khan', true), guardian('g-2', 'Omar Khan', false)];
    http.expectOne(`/api/Students/${STUDENT}`).flush(json({ id: STUDENT, firstName: 'Ali', lastName: 'Khan', guardians }));

    await until(fixture, () => expect(fixture.componentInstance['guardians']().map((g) => g.name)).toEqual(['Sara Khan']));
  });

  it.each([
    ['no boarder', { studentId: '' }, 'Choose a boarder.'],
    ['no guardian', { guardianId: '' }, 'Choose a guardian who may collect the boarder.'],
    ['no reason', { reason: '' }, 'Give a reason.'],
    ['no leaving time', { outAt: '' }, 'Choose when the boarder leaves.'],
    ['no return time', { expectedReturnAt: '' }, 'Choose when the boarder is expected back.'],
    ['a return before the boarder leaves', { expectedReturnAt: '2026-12-26T07:00' }, 'The return must be after the time the boarder leaves.'],
    ['a return at the time the boarder leaves', { expectedReturnAt: '2026-12-26T08:00' }, 'The return must be after the time the boarder leaves.'],
  ])('sends nothing for %s and says why', (_, wrong, message) => {
    const { http, form, submit, messages } = open();
    form.setValue({ ...filled, ...wrong });

    submit();

    expect(messages()).toEqual([message]);
    http.expectNone((r) => r.method === 'POST');
  });

  it('checks the return again when the leaving time changes', () => {
    const { form } = open();
    form.setValue(filled);

    form.patchValue({ outAt: '2026-12-26T19:00' });

    expect(form.get('expectedReturnAt')!.hasError('returnOrder')).toBe(true);
  });

  it('sends the request with the trimmed reason and the guardian who may collect', async () => {
    const { fixture, http, form, submit, close } = open();
    form.setValue({ ...filled, reason: '  Family wedding  ' });

    submit();

    const post = http.expectOne((r) => r.method === 'POST' && r.url === '/api/Hostel/outpasses');
    expect(JSON.parse(post.request.body as string)).toMatchObject({ campusId: CAMPUS, studentId: STUDENT, guardianId: COLLECTING, reason: 'Family wedding' });
    post.flush(json('0190f3a0-0000-7000-8000-000000000040'));
    await until(fixture, () => expect(close).toHaveBeenCalledWith(true));
  });

  it('asks before typed changes are lost', () => expectCancelToAsk(open()));
});
