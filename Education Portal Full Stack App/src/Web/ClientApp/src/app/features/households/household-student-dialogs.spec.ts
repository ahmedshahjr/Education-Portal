import { describe, expect, it } from 'vitest';
import { expectCancelToAsk, renderFormDialog } from '../../shared/testing/form-test-helpers';
import { json, until } from '../../shared/testing/http-test-helpers';
import { AddHouseholdStudentDialog } from './add-household-student.dialog';
import { RemoveHouseholdStudentDialog } from './remove-household-student.dialog';

const required = 'This field is required.';

/** The two forms differ in the student field and the request; the reason rule and the refusals are the same. */
const forms = [
  {
    name: 'AddHouseholdStudentDialog',
    render: () => {
      const view = renderFormDialog(AddHouseholdStudentDialog, { householdId: 'hh-1', candidates: [{ id: 's-1', firstName: 'Sara', lastName: 'Khan', classApplied: 'Class 3' }] });
      view.form.patchValue({ studentId: 's-1' });
      return view;
    },
    url: '/api/Households/hh-1/students/s-1',
  },
  {
    name: 'RemoveHouseholdStudentDialog',
    render: () => renderFormDialog(RemoveHouseholdStudentDialog, { householdId: 'hh-1', studentId: 's-1', studentName: 'Sara Khan' }),
    url: '/api/Households/hh-1/students/s-1/unlink',
  },
];

describe.each(forms)('$name', ({ render, url }) => {
  it.each([
    ['no reason', ''],
    ['a reason of blanks', '   '],
    ['a reason over 500 characters', 'x'.repeat(501)],
  ])('sends nothing for %s', (_, reason) => {
    const { http, form, submit } = render();
    form.patchValue({ reason });
    submit();

    expect(form.controls['reason'].invalid).toBe(true);
    http.expectNone(url);
  });

  it('sends a reason of 500 characters and closes', async () => {
    const { fixture, http, form, submit, close } = render();
    form.patchValue({ reason: 'x'.repeat(500) });
    submit();

    http.expectOne(url).flush(null);
    await until(fixture, () => expect(close).toHaveBeenCalledWith(true));
  });

  it('shows why the server refused and keeps the reason', async () => {
    const { fixture, http, form, submit, messages, close } = render();
    form.patchValue({ reason: 'Same family' });
    submit();

    http.expectOne(url).flush(json({ errors: { StudentId: ['The student is in another household.'] } }), { status: 400, statusText: 'Bad Request' });

    await until(fixture, () => expect(messages()).toEqual(['The student is in another household.']));
    expect(form.controls['reason'].value).toBe('Same family');
    expect(close).not.toHaveBeenCalled();
  });

  it('asks before a typed reason is lost', async () => {
    await expectCancelToAsk(render());
  });
});

it('needs a student to add one', () => {
  const { http, form, submit, messages } = renderFormDialog(AddHouseholdStudentDialog, { householdId: 'hh-1', candidates: [] });
  form.patchValue({ reason: 'Same family' });
  submit();

  expect(messages()).toEqual([required]);
  http.verify();
});
