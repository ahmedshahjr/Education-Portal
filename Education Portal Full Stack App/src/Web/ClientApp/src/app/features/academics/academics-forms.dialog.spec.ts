import { describe, expect, it, vi } from 'vitest';
import { expectCancelToAsk, renderFormDialog } from '../../shared/testing/form-test-helpers';
import { json } from '../../shared/testing/http-test-helpers';
import { CourseFormDialog } from './course-form.dialog';
import { EnrolStudentDialog } from './enrol-student.dialog';

const OFFERING = '0190f3a0-0000-7000-8000-000000000001';
const TEACHER = '0190f3a0-0000-7000-8000-000000000002';
const STUDENT = '0190f3a0-0000-7000-8000-000000000003';
const refused = { status: 400, statusText: 'Bad Request' };

describe('CourseFormDialog', () => {
  const typed = { classOfferingId: OFFERING, name: ' Science ', teacherId: TEACHER };

  it('adds a course with its class and teacher', async () => {
    const { http, form, submit, close } = renderFormDialog(CourseFormDialog, null);
    form.setValue(typed);

    submit();

    const request = http.expectOne({ method: 'POST', url: '/api/Courses' });
    expect(JSON.parse(request.request.body as string)).toEqual({ classOfferingId: OFFERING, name: 'Science', teacherId: TEACHER });
    request.flush(json('c2'));
    await vi.waitFor(() => expect(close).toHaveBeenCalledWith(true));
  });

  it.each(['classOfferingId', 'name', 'teacherId'])('sends nothing without %s and says so', (field) => {
    const { http, form, submit, messages } = renderFormDialog(CourseFormDialog, null);
    form.setValue({ ...typed, [field]: '' });

    submit();

    http.expectNone((r) => r.method === 'POST');
    expect(messages()).toEqual(['This field is required.']);
  });

  it('takes a name of 100 characters and no more', () => {
    const { form } = renderFormDialog(CourseFormDialog, null);

    form.setValue({ ...typed, name: 'a'.repeat(100) });
    expect(form.valid).toBe(true);
    form.patchValue({ name: 'a'.repeat(101) });
    expect(form.valid).toBe(false);
  });

  it('shows why the server refused the course and keeps what was typed', async () => {
    const { fixture, http, form, submit, messages, close } = renderFormDialog(CourseFormDialog, null);
    form.setValue(typed);
    submit();

    http.expectOne({ method: 'POST', url: '/api/Courses' }).flush(json({ errors: { Name: ['The class has this course.'] } }), refused);

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(messages()).toEqual(['The class has this course.']);
    });
    expect(form.getRawValue()).toEqual(typed);
    expect(close).not.toHaveBeenCalled();
  });

  it('asks before Cancel loses typed changes', async () => {
    await expectCancelToAsk(renderFormDialog(CourseFormDialog, null));
  });
});

describe('EnrolStudentDialog', () => {
  const fresh = { classOfferingId: '' };

  it('enrols the student in the class offering', async () => {
    const { http, form, submit, close } = renderFormDialog(EnrolStudentDialog, fresh);
    form.setValue({ studentId: STUDENT, classOfferingId: OFFERING });

    submit();

    const request = http.expectOne((r) => r.url === '/api/Enrolments' && r.method === 'POST');
    expect(JSON.parse(request.request.body as string)).toEqual({ studentId: STUDENT, classOfferingId: OFFERING });
    request.flush(json('e1'));
    await vi.waitFor(() => expect(close).toHaveBeenCalledWith(OFFERING));
  });

  it('sends nothing until a student and a class are chosen', () => {
    const { http, submit, messages } = renderFormDialog(EnrolStudentDialog, fresh);

    submit();

    http.expectNone((r) => r.method === 'POST');
    expect(messages()).toEqual(['This field is required.', 'This field is required.']);
  });

  it('shows why the server refused the student and keeps the choice', async () => {
    const { fixture, http, form, submit, messages, close } = renderFormDialog(EnrolStudentDialog, { classOfferingId: OFFERING });
    form.patchValue({ studentId: STUDENT });
    submit();

    http.expectOne((r) => r.method === 'POST').flush(json({ errors: { StudentId: ['The student is in this class.'] } }), refused);

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(messages()).toEqual(['The student is in this class.']);
    });
    expect(form.getRawValue()).toEqual({ studentId: STUDENT, classOfferingId: OFFERING });
    expect(close).not.toHaveBeenCalled();
  });

  it('asks before Cancel loses typed changes', async () => {
    await expectCancelToAsk(renderFormDialog(EnrolStudentDialog, fresh));
  });
});
