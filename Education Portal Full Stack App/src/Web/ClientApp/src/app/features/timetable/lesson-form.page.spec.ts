import { describe, expect, it, vi } from 'vitest';
import { expectFormRoute, renderFormPage } from '../../shared/testing/form-test-helpers';
import { buttonWithText, json } from '../../shared/testing/http-test-helpers';
import { AccessRight, ModuleCode } from '../../web-api-client';
import { LessonFormPage } from './lesson-form.page';

const COURSE = '0190f3a0-0000-7000-8000-000000000001';
const SLOT = '0190f3a0-0000-7000-8000-000000000002';
const CAMPUS = '0190f3a0-0000-7000-8000-000000000003';
const typed = { courseId: COURSE, day: 'Wednesday', start: '08:30', end: '09:15', campusId: CAMPUS, room: ' Lab 1 ' };
const lesson = { id: SLOT, courseId: COURSE, courseName: 'Math', day: 'Tuesday', start: '09:00:00', end: '10:00:00', campusId: CAMPUS, room: 'Room 2' };

function render(params: Record<string, string> = {}) {
  const page = renderFormPage(LessonFormPage, { params });
  page.http.expectOne((r) => r.url.startsWith('/api/Courses')).flush(json([{ id: COURSE, name: 'Math', classOfferingId: 'o', teacherId: 't' }]));
  page.http.expectOne('/api/Campuses').flush(json([{ id: CAMPUS, name: 'Main campus' }]));
  return page;
}

async function edit(slots: unknown[] = [lesson]) {
  const page = render({ slotId: SLOT });
  page.http.expectOne((r) => r.url.startsWith('/api/TimetableSlots') && r.method === 'GET').flush(json(slots));
  await vi.waitFor(() => expect(page.form.getRawValue().start + page.fixture.componentInstance['errors']().join()).not.toBe(''));
  page.fixture.detectChanges();
  return page;
}

describe('LessonFormPage: add', () => {
  it('adds a lesson with times the server understands and goes back to the timetable', async () => {
    const { fixture, http, form, submit, navigate } = render();
    form.setValue(typed);
    form.markAsDirty();
    expect(fixture.componentInstance.hasUnsavedChanges()).toBe(true);

    submit();

    const request = http.expectOne({ method: 'POST', url: '/api/TimetableSlots' });
    expect(JSON.parse(request.request.body as string)).toEqual({ courseId: COURSE, day: 'Wednesday', start: '08:30:00', end: '09:15:00', campusId: CAMPUS, room: 'Lab 1' });
    request.flush(json('s3'));
    await vi.waitFor(() => expect(navigate).toHaveBeenCalledWith(['/timetable']));
    expect(fixture.componentInstance.hasUnsavedChanges()).toBe(false);
  });

  const required = 'This field is required.';
  const order = 'The end time must be after the start time.';
  it.each([
    ['no course', { courseId: '' }, required],
    ['no campus', { campusId: null }, required],
    ['no start', { start: '' }, required],
    ['no end', { end: '' }, required],
    ['an end before the start', { start: '10:00', end: '09:00' }, order],
    ['an end at the moment it starts', { start: '10:00', end: '10:00' }, order],
  ])('sends nothing for %s and says why', (_, wrong, message) => {
    const { element, http, form, submit, messages } = render();
    form.setValue({ ...typed, ...wrong });

    submit();
    buttonWithText(element, 'Check for clashes')!.click();

    http.expectNone((r) => r.method === 'POST');
    expect(messages()).toEqual([message]);
  });

  it('tells which kind of clash a lesson would have, without saving it', async () => {
    const { fixture, element, http, form, messages } = render();
    form.setValue({ ...typed, day: 'Tuesday', start: '09:30', end: '10:30', room: 'Room 2' });
    buttonWithText(element, 'Check for clashes')!.click();

    const request = http.expectOne((r) => r.url === '/api/TimetableSlots/conflicts');
    expect(JSON.parse(request.request.body as string)).toMatchObject({ courseId: COURSE, day: 'Tuesday', room: 'Room 2' });
    request.flush(json([{ slotId: SLOT, kind: 'Room' }]));

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(messages()).toEqual(['The room is already booked at this time.']);
    });
    http.expectNone((r) => r.method === 'POST');
  });

  it('says when a lesson fits the timetable', async () => {
    const { fixture, element, http, form } = render();
    form.setValue(typed);
    buttonWithText(element, 'Check for clashes')!.click();

    http.expectOne((r) => r.url === '/api/TimetableSlots/conflicts').flush(json([]));

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('No clashes');
    });
  });
});

describe('LessonFormPage: edit', () => {
  it('moves a lesson through its id, keeping its course', async () => {
    const { http, form, submit, navigate } = await edit();
    expect(form.getRawValue()).toEqual({ courseId: COURSE, day: 'Tuesday', start: '09:00', end: '10:00', campusId: CAMPUS, room: 'Room 2' });
    expect(form.controls['courseId'].disabled).toBe(true);
    form.patchValue({ day: 'Thursday', start: '10:00', end: '11:00', room: '' });

    submit();

    const request = http.expectOne({ method: 'PUT', url: `/api/TimetableSlots/${SLOT}` });
    expect(JSON.parse(request.request.body as string)).toEqual({ day: 'Thursday', start: '10:00:00', end: '11:00:00', campusId: CAMPUS });
    request.flush(null, { status: 204, statusText: 'No Content' });
    await vi.waitFor(() => expect(navigate).toHaveBeenCalledOnce());
  });

  it('leaves the lesson itself out of the clash check', async () => {
    const { element, http } = await edit();

    buttonWithText(element, 'Check for clashes')!.click();

    const request = http.expectOne((r) => r.url === '/api/TimetableSlots/conflicts');
    expect(JSON.parse(request.request.body as string)).toMatchObject({ slotId: SLOT });
  });

  it('shows why the server refused the lesson and keeps what was typed', async () => {
    const { fixture, http, form, submit, messages, navigate } = await edit();
    form.patchValue({ room: 'Lab 1' });
    submit();

    http.expectOne((r) => r.method === 'PUT').flush(json({ errors: { Room: ['The room is booked.'] } }), { status: 400, statusText: 'Bad Request' });

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(messages()).toEqual(['The room is booked.']);
    });
    expect(form.getRawValue().room).toBe('Lab 1');
    expect(navigate).not.toHaveBeenCalled();
  });

  it('says so and saves nothing when the lesson is gone', async () => {
    const { http, form, submit, messages } = await edit([]);
    expect(messages()[0]).toContain('This lesson was not found.');
    form.patchValue(typed);

    submit();

    http.expectNone((r) => r.method === 'PUT');
  });
});

describe('lesson form routes', () => {
  it.each([
    ['timetable/lessons/new', AccessRight.Create],
    ['timetable/lessons/:slotId/edit', AccessRight.Edit],
  ])('%s needs the Timetable module and the %s right, and asks before typed changes are lost', async (path, right) => {
    await expectFormRoute(path, ModuleCode.Timetable, right);
  });
});
