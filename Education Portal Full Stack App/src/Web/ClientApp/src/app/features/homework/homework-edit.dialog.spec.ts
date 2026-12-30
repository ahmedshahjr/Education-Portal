import { describe, expect, it, vi } from 'vitest';
import { expectCancelToAsk, renderFormDialog } from '../../shared/testing/form-test-helpers';
import { json } from '../../shared/testing/http-test-helpers';
import { AssignmentDto } from '../../web-api-client';
import { toDateTimeLocal } from './homework-assignments.logic';
import { HomeworkEditDialog } from './homework-edit.dialog';

const HOMEWORK = '0190f3a0-0000-7000-8000-000000000020';
const HOUR = 60 * 60 * 1000;
const due = toDateTimeLocal(new Date(Date.now() + 24 * HOUR));

const render = () =>
  renderFormDialog(
    HomeworkEditDialog,
    AssignmentDto.fromJS({ id: HOMEWORK, title: 'Fractions worksheet', instructions: 'Solve questions 1 to 10.', publishedAt: new Date(Date.now() - HOUR).toISOString(), dueAt: new Date(due).toISOString() })
  );

describe('HomeworkEditDialog', () => {
  it('sends the edited title, instructions and due time', async () => {
    const { http, form, submit, close } = render();
    expect(form.getRawValue()).toEqual({ title: 'Fractions worksheet', instructions: 'Solve questions 1 to 10.', dueAt: due });
    form.patchValue({ title: 'Fractions worksheet, part 2' });

    submit();

    const update = http.expectOne({ method: 'POST', url: '/api/Assignments/update' });
    expect(JSON.parse(update.request.body as string)).toEqual({
      assignmentId: HOMEWORK, title: 'Fractions worksheet, part 2', instructions: 'Solve questions 1 to 10.', dueAt: new Date(due).toISOString(),
    });
    update.flush(null);
    await vi.waitFor(() => expect(close).toHaveBeenCalledWith(true));
  });

  it.each([
    ['no title', { title: '' }, 'This field is required.'],
    ['no due date', { dueAt: '' }, 'This field is required.'],
    ['a due date before the publish time', { dueAt: toDateTimeLocal(new Date(Date.now() - 48 * HOUR)) }, 'The due date cannot be before the time the homework was published.'],
  ])('sends nothing for %s and says why', (_, wrong, message) => {
    const { http, form, submit, messages } = render();
    form.patchValue(wrong);

    submit();

    http.expectNone('/api/Assignments/update');
    expect(messages()).toEqual([message]);
  });

  it('shows why the server refused the change and keeps what was typed', async () => {
    const { fixture, http, form, submit, messages, close } = render();
    form.patchValue({ title: 'Part 2' });
    submit();

    http.expectOne('/api/Assignments/update').flush(json({ errors: { AssignmentId: ['The homework is archived.'] } }), { status: 400, statusText: 'Bad Request' });

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(messages()).toEqual(['The homework is archived.']);
    });
    expect(form.getRawValue().title).toBe('Part 2');
    expect(close).not.toHaveBeenCalled();
  });

  it('asks before the back step loses typed changes', async () => {
    await expectCancelToAsk(render());
  });
});
