import { afterEach, describe, expect, it } from 'vitest';
import { expectCancelToAsk, renderFormDialog } from '../../shared/testing/form-test-helpers';
import { json, until } from '../../shared/testing/http-test-helpers';
import { pickOption } from '../../shared/testing/render-dialog';
import { AchievementCategory } from '../../web-api-client';
import { AddClubMemberDialog } from './add-club-member.dialog';
import { ACHIEVEMENT_REMARKS_MAX_LENGTH, ACHIEVEMENT_TITLE_MAX_LENGTH } from './clubs.logic';
import { LogAchievementDialog } from './log-achievement.dialog';

const students = [{ id: 'stu-2', firstName: 'Sara', lastName: 'Ahmed' }];

afterEach(() => document.querySelectorAll('.cdk-overlay-container').forEach((overlay) => overlay.replaceChildren()));

describe('AddClubMemberDialog', () => {
  const MEMBERS = { method: 'POST', url: '/api/Clubs/club-1/members' };
  const open = () => renderFormDialog(AddClubMemberDialog, { clubId: 'club-1', students });

  it('puts the chosen student on the roster', async () => {
    const { fixture, http, element, submit, close } = open();
    await pickOption(element, 'studentId', 'Sara Ahmed');

    submit();

    const post = http.expectOne(MEMBERS);
    expect(JSON.parse(post.request.body as string)).toEqual({ studentId: 'stu-2' });
    post.flush(null);
    await until(fixture, () => expect(close).toHaveBeenCalledWith(true));
  });

  it('sends nothing without a student and says why', () => {
    const { http, submit, messages } = open();

    submit();

    expect(messages()).toEqual(['Choose a student.']);
    http.expectNone(MEMBERS);
  });

  it('stays open and shows why when the club is full', async () => {
    const { fixture, http, form, submit, messages, close } = open();
    form.setValue({ studentId: 'stu-2' });

    submit();
    http.expectOne(MEMBERS).flush(json({ title: 'Validation', status: 400, errors: { StudentId: ['The club is full.'] } }), { status: 400, statusText: 'Bad Request' });

    await until(fixture, () => expect(messages()).toEqual(['The club is full.']));
    expect(close).not.toHaveBeenCalled();
  });
});

describe('LogAchievementDialog', () => {
  const URL = '/api/StudentAchievements';
  const club = { id: 'club-1', campusId: 'c-1', name: 'Robotics' };
  const filled = { studentId: 'stu-2', category: AchievementCategory.Sports, title: 'First place', achievedOn: new Date(2026, 2, 1) as Date | null, remarks: '' };
  const open = () => renderFormDialog(LogAchievementDialog, { club, students });

  it('logs the achievement for the club and its campus', async () => {
    const { fixture, http, form, submit, close } = open();
    form.setValue({ ...filled, title: ' First place ', remarks: ' Regional round ' });

    submit();

    const post = http.expectOne({ method: 'POST', url: URL });
    expect(JSON.parse(post.request.body as string)).toEqual({
      studentId: 'stu-2',
      campusId: 'c-1',
      clubId: 'club-1',
      category: 'Sports',
      title: 'First place',
      achievedOn: '2026-03-01',
      remarks: 'Regional round',
    });
    post.flush(json('a-1'));
    await until(fixture, () => expect(close).toHaveBeenCalledWith(true));
  });

  it.each([
    ['no student', { studentId: '' }, 'Choose a student.'],
    ['a title of only spaces', { title: '  ' }, 'Enter a title.'],
    ['a title over the limit', { title: 'x'.repeat(ACHIEVEMENT_TITLE_MAX_LENGTH + 1) }, 'Enter a title.'],
    ['no date', { achievedOn: null }, 'Choose the date.'],
  ])('sends nothing for %s and says why', (_, wrong, message) => {
    const { http, form, submit, messages } = open();
    form.setValue({ ...filled, ...wrong });

    submit();

    expect(messages()).toEqual([message]);
    http.expectNone(URL);
  });

  it('sends nothing for remarks over the limit', () => {
    const { http, form, submit } = open();
    form.setValue({ ...filled, remarks: 'x'.repeat(ACHIEVEMENT_REMARKS_MAX_LENGTH + 1) });

    submit();

    expect(form.get('remarks')!.hasError('maxlength')).toBe(true);
    http.expectNone(URL);
  });

  it('asks before typed changes are lost', () => expectCancelToAsk(open()));
});
