import { describe, expect, it } from 'vitest';
import { expectFormRoute, renderFormPage } from '../../shared/testing/form-test-helpers';
import { json, until } from '../../shared/testing/http-test-helpers';
import { AccessRight, ClubCategory, ModuleCode } from '../../web-api-client';
import { ClubFormPage } from './club-form.page';
import { CLUB_NAME_MAX_LENGTH, CLUB_SCHEDULE_MAX_LENGTH, CLUB_SEAT_CAPACITY_MAX, CLUB_SEAT_CAPACITY_MIN } from './clubs.logic';

const CAMPUSES = [{ id: 'c-1', name: 'North' }, { id: 'c-2', name: 'South' }];
const CREATE = { method: 'POST', url: '/api/Clubs' };
const staffOf = (campusId: string) => `/api/StaffProfiles?campusId=${campusId}`;
const filled = {
  name: 'Robotics',
  campusId: 'c-1',
  description: '',
  category: ClubCategory.Technology as ClubCategory,
  schedule: 'Thursdays 3pm',
  facultyAdvisorId: '',
  seatCapacity: 25 as number | null,
};
const SEATS = 'Enter between 1 and 1000 seats.';

describe('ClubFormPage, a new club', () => {
  const open = (query: Record<string, string> = {}) => {
    const page = renderFormPage(ClubFormPage, { query });
    page.http.expectOne('/api/Campuses').flush(json(CAMPUSES));
    return page;
  };

  it('starts on the campus the list was on and reads its staff', async () => {
    const { fixture, http, form } = open({ campusId: 'c-2' });

    await until(fixture, () => expect(form.value.campusId).toBe('c-2'));

    http.expectOne(staffOf('c-2'));
  });

  it('adds the club and goes back to the list', async () => {
    const { fixture, http, form, submit, navigate } = open();
    form.setValue({ ...filled, name: ' Robotics ' });
    form.markAsDirty();

    submit();

    const post = http.expectOne(CREATE);
    expect(JSON.parse(post.request.body as string)).toEqual({ name: 'Robotics', campusId: 'c-1', category: 'Technology', schedule: 'Thursdays 3pm', seatCapacity: 25 });
    post.flush(json('club-1'));
    await until(fixture, () => expect(navigate).toHaveBeenCalledWith(['/clubs']));
    expect(fixture.componentInstance.hasUnsavedChanges()).toBe(false);
  });

  it.each([CLUB_SEAT_CAPACITY_MIN, CLUB_SEAT_CAPACITY_MAX])('accepts %s seats', (seatCapacity) => {
    const { http, form, submit } = open();
    form.setValue({ ...filled, seatCapacity });

    submit();

    http.expectOne(CREATE);
  });

  it.each([
    ['a name of only spaces', { name: '  ' }, "Enter the club's name."],
    ['a name over the limit', { name: 'x'.repeat(CLUB_NAME_MAX_LENGTH + 1) }, "Enter the club's name."],
    ['no campus', { campusId: '' }, 'Choose a campus.'],
    ['a schedule over the limit', { schedule: 'x'.repeat(CLUB_SCHEDULE_MAX_LENGTH + 1) }, 'Keep the schedule under 200 characters.'],
    ['no seats', { seatCapacity: null }, SEATS],
    ['too few seats', { seatCapacity: CLUB_SEAT_CAPACITY_MIN - 1 }, SEATS],
    ['too many seats', { seatCapacity: CLUB_SEAT_CAPACITY_MAX + 1 }, SEATS],
  ])('sends nothing for %s and says why', (_, wrong, message) => {
    const { http, form, submit, messages } = open();
    form.setValue({ ...filled, ...wrong });

    submit();

    expect(messages()).toEqual([message]);
    http.expectNone(CREATE);
  });

  it('keeps the form and shows why when the server refuses', async () => {
    const { fixture, http, form, submit, messages, navigate } = open();
    form.setValue(filled);

    submit();
    http.expectOne(CREATE).flush(json({ title: 'Validation', status: 400, errors: { Name: ['This name is taken.'] } }), { status: 400, statusText: 'Bad Request' });

    await until(fixture, () => expect(messages()).toEqual(['This name is taken.']));
    expect(navigate).not.toHaveBeenCalled();
  });

  it('needs the Create right and both modules, and asks before typed changes are lost', () =>
    expectFormRoute('clubs/new', ModuleCode.Clubs, AccessRight.Create, [ModuleCode.AcademicSetup]));
});

describe('ClubFormPage, an existing club', () => {
  const club = {
    id: 'club-1',
    campusId: 'c-1',
    name: 'Robotics',
    description: 'Builds robots.',
    category: 'Technology',
    schedule: 'Thursdays 3pm',
    seatCapacity: 25,
    members: 4,
    isActive: true,
    facultyAdvisorId: 'staff-1',
    facultyAdvisorName: 'Sara Khan',
  };
  const open = () => {
    const page = renderFormPage(ClubFormPage, { params: { id: 'club-1' } });
    page.http.expectOne('/api/Campuses').flush(json(CAMPUSES));
    return page;
  };
  const openLoaded = async () => {
    const page = open();
    page.http.expectOne('/api/Clubs/club-1').flush(json({ club, members: [], achievements: [] }));
    await until(page.fixture, () => expect(page.form.value.name).toBe('Robotics'));
    return page;
  };

  it('shows the saved values, with the campus fixed and the advisor named', async () => {
    const { fixture, http, element, form } = await openLoaded();
    http.expectOne(staffOf('c-1')).flush(json([]));

    await until(fixture, () => expect(element.querySelector('[formcontrolname="facultyAdvisorId"]')?.textContent).toContain('Sara Khan'));
    expect(form.get('campusId')!.disabled).toBe(true);
    expect(form.getRawValue()).toMatchObject({ campusId: 'c-1', description: 'Builds robots.', seatCapacity: 25 });
  });

  it('saves the changes without a campus', async () => {
    const { fixture, http, form, submit, navigate } = await openLoaded();
    form.patchValue({ name: 'Robotics team', facultyAdvisorId: '' });

    submit();

    const put = http.expectOne({ method: 'PUT', url: '/api/Clubs/club-1' });
    expect(JSON.parse(put.request.body as string)).toEqual({
      name: 'Robotics team',
      description: 'Builds robots.',
      category: 'Technology',
      schedule: 'Thursdays 3pm',
      seatCapacity: 25,
    });
    put.flush(null);
    await until(fixture, () => expect(navigate).toHaveBeenCalledWith(['/clubs']));
  });

  it('saves nothing when the club could not be read', async () => {
    const { fixture, http, form, submit, messages } = open();
    http.expectOne('/api/Clubs/club-1').flush(new Blob(['{}']), { status: 404, statusText: 'Not Found' });
    await until(fixture, () => expect(messages()).toHaveLength(1));
    form.patchValue({ name: 'Other' });

    submit();

    http.expectNone({ method: 'PUT', url: '/api/Clubs/club-1' });
  });

  it('needs the Edit right and both modules, and asks before typed changes are lost', () =>
    expectFormRoute('clubs/:id/edit', ModuleCode.Clubs, AccessRight.Edit, [ModuleCode.AcademicSetup]));
});
