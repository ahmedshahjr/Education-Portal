import { describe, expect, it } from 'vitest';
import { expectCancelToAsk, renderFormDialog } from '../../shared/testing/form-test-helpers';
import { json, until } from '../../shared/testing/http-test-helpers';
import { GuardianAuthorityDialog } from './guardian-authority.dialog';

const link = {
  guardianId: 'g-1',
  guardianName: 'Hina Khan',
  studentId: 's-1',
  studentName: 'Ali Khan',
  hasLegalCustody: true,
  canCollectStudent: false,
  receivesAcademicNotices: false,
  receivesFinancialNotices: true,
};
const URL = '/api/UserDetails/g-1/children/s-1/authority';

describe('GuardianAuthorityDialog', () => {
  it('names the guardian and the student, starts from the flags they have and saves the changed ones', async () => {
    const { fixture, element, http, form, submit, close } = renderFormDialog(GuardianAuthorityDialog, link);
    expect(element.textContent).toContain('Hina Khan (Ali Khan)');
    expect(form.getRawValue()).toEqual({ hasLegalCustody: true, canCollectStudent: false, receivesAcademicNotices: false, receivesFinancialNotices: true });

    element.querySelector<HTMLInputElement>('mat-checkbox[formcontrolname="canCollectStudent"] input')!.click();
    submit();

    const put = http.expectOne({ method: 'PUT', url: URL });
    expect(JSON.parse(put.request.body as string)).toEqual({
      parentId: 'g-1',
      studentId: 's-1',
      hasLegalCustody: true,
      canCollectStudent: true,
      receivesAcademicNotices: false,
      receivesFinancialNotices: true,
    });
    put.flush(null, { status: 204, statusText: 'No Content' });
    await until(fixture, () => expect(close).toHaveBeenCalledWith(true));
  });

  it('shows why the server refused the change and keeps the choice', async () => {
    const { fixture, http, form, submit, messages, close } = renderFormDialog(GuardianAuthorityDialog, link);
    form.controls['canCollectStudent'].setValue(true);
    submit();

    http.expectOne(URL).flush(json({ errors: { StudentId: ['This guardian is not linked.'] } }), { status: 400, statusText: 'Bad Request' });

    await until(fixture, () => expect(messages()).toEqual(['This guardian is not linked.']));
    expect(form.controls['canCollectStudent'].value).toBe(true);
    expect(close).not.toHaveBeenCalled();
  });

  it('asks before a changed choice is lost', async () => {
    await expectCancelToAsk(renderFormDialog(GuardianAuthorityDialog, link));
  });
});
