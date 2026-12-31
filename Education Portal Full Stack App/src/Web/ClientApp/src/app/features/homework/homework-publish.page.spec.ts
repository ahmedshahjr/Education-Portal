import { describe, expect, it, vi } from 'vitest';
import { expectFormRoute, renderFormPage } from '../../shared/testing/form-test-helpers';
import { buttonWithText, json } from '../../shared/testing/http-test-helpers';
import { AccessRight, ModuleCode } from '../../web-api-client';
import { toDateTimeLocal } from './homework-assignments.logic';
import { HomeworkPublishPage } from './homework-publish.page';

const COURSE = '0190f3a0-0000-7000-8000-000000000001';
const OFFERING = '0190f3a0-0000-7000-8000-000000000002';
const CAMPUS = '0190f3a0-0000-7000-8000-000000000003';
const HOMEWORK = '0190f3a0-0000-7000-8000-000000000020';
const WORKSHEETS = `/api/Assignments/${HOMEWORK}/worksheets`;
const tomorrow = toDateTimeLocal(new Date(Date.now() + 24 * 60 * 60 * 1000));
const typed = { courseId: COURSE, title: '  Read chapter 3  ', instructions: '', dueAt: tomorrow, submissionMode: 'DigitalUpload', maxMarks: 10 };
const pdf = () => new File(['%PDF-1.4 sheet'], 'sheet.pdf', { type: 'application/pdf' });

async function render(query: Record<string, string> = {}, campusId: string | null = CAMPUS) {
  const page = renderFormPage(HomeworkPublishPage, { query });
  page.http.expectOne((r) => r.url.startsWith('/api/Courses')).flush(json([{ id: COURSE, name: 'Math', classOfferingId: OFFERING, teacherId: 't' }]));
  page.http.expectOne((r) => r.url.startsWith('/api/ClassOfferings')).flush(json([{ id: OFFERING, campusId, level: 'Class1', academicYear: '2026-27' }]));
  const { lookups } = page.fixture.componentInstance as unknown as { lookups: { courses(): unknown[]; offerings(): unknown[] } };
  await vi.waitFor(() => expect([lookups.courses().length, lookups.offerings().length]).toEqual([1, 1]));
  page.fixture.detectChanges();
  return page;
}

type Page = Awaited<ReturnType<typeof render>>;

/** Picks files the way the browser does, and waits until the page shows `answer`. */
async function chooseFiles({ fixture, element }: Page, files: File[], answer: string): Promise<void> {
  const input = element.querySelector<HTMLInputElement>('input[aria-label="Choose worksheets to attach when the homework is published"]')!;
  Object.defineProperty(input, 'files', { value: files, configurable: true });
  input.dispatchEvent(new Event('change'));
  await vi.waitFor(() => {
    fixture.detectChanges();
    expect(element.textContent).toContain(answer);
  });
}

const isPublish = (r: { method: string; url: string }) => r.method === 'POST' && r.url === '/api/Assignments';
const opened = [['/homework'], { queryParams: { courseId: COURSE, open: HOMEWORK } }];

describe('HomeworkPublishPage', () => {
  it('publishes to the campus of the course class, then opens the homework in the list', async () => {
    const { fixture, http, form, submit, navigate } = await render();
    form.setValue(typed);
    form.markAsDirty();
    expect(fixture.componentInstance.hasUnsavedChanges()).toBe(true);

    submit();

    const post = http.expectOne(isPublish);
    const sent = JSON.parse(post.request.body as string) as Record<string, unknown>;
    expect(sent).toMatchObject({ campusId: CAMPUS, courseId: COURSE, title: 'Read chapter 3', maxMarks: 10, submissionMode: 'DigitalUpload', dueAt: new Date(tomorrow).toISOString() });
    expect(sent['instructions']).toBeUndefined();
    post.flush(json(HOMEWORK));
    await vi.waitFor(() => expect(navigate).toHaveBeenCalledWith(...opened));
    expect(fixture.componentInstance.hasUnsavedChanges()).toBe(false);
  });

  it('chooses the course it is opened for', async () => {
    const { form } = await render({ courseId: COURSE });

    expect(form.getRawValue().courseId).toBe(COURSE);
    expect(form.dirty).toBe(false);
  });

  const required = 'This field is required.';
  it.each([
    ['no course', { courseId: '' }, required],
    ['no title', { title: '' }, required],
    ['no due date', { dueAt: '' }, required],
    ['a due date in the past', { dueAt: '2001-01-01T09:00' }, 'The due date must be later than now.'],
    ['zero marks', { maxMarks: 0 }, 'Max marks must be greater than zero.'],
  ])('sends nothing for %s and says why', async (_, wrong, message) => {
    const { http, form, submit, messages } = await render();
    form.setValue({ ...typed, ...wrong });

    submit();

    http.expectNone(isPublish);
    expect(messages()).toEqual([message]);
  });

  it('refuses a course whose class is not on a campus', async () => {
    const { http, form, submit, messages } = await render({}, null);
    form.setValue(typed);

    submit();

    http.expectNone(isPublish);
    expect(messages()[0]).toContain('is not on a campus');
  });

  it('shows why the server refused the homework and keeps what was typed', async () => {
    const { fixture, http, form, submit, messages, navigate } = await render();
    form.setValue(typed);
    submit();

    http.expectOne(isPublish).flush(json({ errors: { CourseId: ['This is not your course.'] } }), { status: 400, statusText: 'Bad Request' });

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(messages()).toEqual(['This is not your course.']);
    });
    expect(form.getRawValue()).toEqual(typed);
    expect(navigate).not.toHaveBeenCalled();
  });

  it('publishes the homework with its chosen files, then attaches each file to it', async () => {
    const page = await render();
    page.form.setValue(typed);
    await chooseFiles(page, [pdf()], 'sheet.pdf');
    expect(page.element.querySelector('app-form-section li')?.textContent).toContain('sheet.pdf');
    page.submit();

    page.http.expectOne(isPublish).flush(json(HOMEWORK));

    const upload = await vi.waitFor(() => page.http.expectOne(WORKSHEETS));
    expect(upload.request.body).toBeInstanceOf(FormData);
    expect(page.navigate).not.toHaveBeenCalled();
    upload.flush(null);
    await vi.waitFor(() => expect(page.navigate).toHaveBeenCalledWith(...opened));
  });

  it('keeps the homework published when an attachment fails, and retries only the attachment', async () => {
    const page = await render();
    page.form.setValue(typed);
    await chooseFiles(page, [pdf()], 'sheet.pdf');
    page.submit();
    page.http.expectOne(isPublish).flush(json(HOMEWORK));
    (await vi.waitFor(() => page.http.expectOne(WORKSHEETS))).flush({ title: 'Upload failed' }, { status: 500, statusText: 'Server Error' });
    await vi.waitFor(() => {
      page.fixture.detectChanges();
      expect(page.element.textContent).toContain('The homework is published, but these files are not attached yet.');
    });
    expect(page.fixture.componentInstance.hasUnsavedChanges()).toBe(false);

    // Save does the same as the retry button: it never publishes a second time.
    page.submit();
    page.http.expectNone(isPublish);
    (await vi.waitFor(() => page.http.expectOne(WORKSHEETS))).flush(null, { status: 500, statusText: 'Server Error' });
    await vi.waitFor(() => {
      page.fixture.detectChanges();
      expect(buttonWithText(page.element, 'Retry attaching worksheets')).toBeTruthy();
    });

    buttonWithText(page.element, 'Retry attaching worksheets')!.click();
    page.http.expectNone(isPublish);
    (await vi.waitFor(() => page.http.expectOne(WORKSHEETS))).flush(null);
    await vi.waitFor(() => expect(page.navigate).toHaveBeenCalledWith(...opened));
  });

  it('opens the published homework on Cancel while a file is still waiting', async () => {
    const page = await render();
    page.form.setValue(typed);
    await chooseFiles(page, [pdf()], 'sheet.pdf');
    page.submit();
    page.http.expectOne(isPublish).flush(json(HOMEWORK));
    (await vi.waitFor(() => page.http.expectOne(WORKSHEETS))).flush(null, { status: 500, statusText: 'Server Error' });
    await vi.waitFor(() => {
      page.fixture.detectChanges();
      expect(buttonWithText(page.element, 'Cancel')!.disabled).toBe(false);
    });

    buttonWithText(page.element, 'Cancel')!.click();

    expect(page.navigate).toHaveBeenCalledWith(...opened);
  });

  it.each([
    ['a file of another type', () => [new File(['plain text'], 'notes.txt', { type: 'text/plain' })], 'Attach a PDF, PNG, JPEG or WebP file.'],
    ['four files', () => [pdf(), pdf(), pdf(), pdf()], 'A homework takes at most three worksheets.'],
  ])('refuses %s before anything is sent', async (_, files, message) => {
    const page = await render();

    await chooseFiles(page, files(), message);

    expect(page.element.querySelector('app-form-section li')).toBeNull();
  });

  it('counts chosen files as changes that can be lost', async () => {
    const page = await render();

    await chooseFiles(page, [pdf()], 'sheet.pdf');

    expect(page.fixture.componentInstance.hasUnsavedChanges()).toBe(true);
  });
});

describe('homework publish route', () => {
  it('needs the LMS module and the Create right, and asks before typed changes are lost', async () => {
    await expectFormRoute('homework/new', ModuleCode.Lms, AccessRight.Create);
  });
});
