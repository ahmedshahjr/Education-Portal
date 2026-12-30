import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Type } from '@angular/core';
import { By } from '@angular/platform-browser';
import { ActivatedRoute, convertToParamMap } from '@angular/router';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL, AssignmentDto, AssignmentSubmissionDto, AssignmentSubmissionMode, HomeworkCompletion } from '../../web-api-client';
import { HomeworkAssignmentsPage } from './homework-assignments.page';
import { HomeworkListComponent } from './homework-list.component';
import { HomeworkPublishComponent } from './homework-publish.component';
import { HomeworkRosterComponent } from './homework-roster.component';

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const COURSE = '0190f3a0-0000-7000-8000-000000000001';
const OFFERING = '0190f3a0-0000-7000-8000-000000000002';
const CAMPUS = '0190f3a0-0000-7000-8000-000000000003';
const HOMEWORK = '0190f3a0-0000-7000-8000-000000000020';
const ALI = '0190f3a0-0000-7000-8000-000000000011';
const SARA = '0190f3a0-0000-7000-8000-000000000012';

const TOMORROW = new Date(Date.now() + 24 * 60 * 60 * 1000);
/** A value for the datetime-local input, in local time (the form reads it the same way). */
const tomorrowLocal = (() => {
  const pad = (n: number) => String(n).padStart(2, '0');
  return `${TOMORROW.getFullYear()}-${pad(TOMORROW.getMonth() + 1)}-${pad(TOMORROW.getDate())}T09:00`;
})();

/** The instance of a component drawn inside the page. */
function child<T>(fixture: ComponentFixture<unknown>, component: Type<unknown>): T {
  return fixture.debugElement.query(By.directive(component)).componentInstance as T;
}

/** Opens a homework for grading and draws the panel, which then asks for what it shows. */
function openGrading(fixture: ComponentFixture<HomeworkAssignmentsPage>, assignment: AssignmentDto): void {
  (fixture.componentInstance as unknown as { openGrading(a: AssignmentDto): void }).openGrading(assignment);
  fixture.detectChanges();
}

interface Publisher {
  publish(): void;
  busy(): boolean;
}

interface Host {
  form: { setValue(value: unknown): void; patchValue(value: unknown): void; markAllAsTouched(): void; valid: boolean };
}

async function render(query: Record<string, string> = {}, everyCourse: unknown[] = []) {
  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      { provide: API_BASE_URL, useValue: '' },
      { provide: ActivatedRoute, useValue: { snapshot: { queryParamMap: convertToParamMap(query) } } },
    ],
  });
  const fixture = TestBed.createComponent(HomeworkAssignmentsPage);
  const http = TestBed.inject(HttpTestingController);
  fixture.detectChanges();
  // Without a course chosen the screen lists every course's homework; opened from a lesson, that request is dropped for the course's.
  const all = http.expectOne('/api/Assignments');
  if (!all.cancelled) all.flush(blob(everyCourse));
  http.expectOne((r) => r.url.startsWith('/api/Courses')).flush(blob([{ id: COURSE, name: 'Math', classOfferingId: OFFERING, teacherId: 't' }]));
  http.expectOne((r) => r.url.startsWith('/api/ClassOfferings')).flush(blob([{ id: OFFERING, campusId: CAMPUS, level: 'Class1', academicYear: '2026-27', monthlyFee: 0, currencyCode: 'PKR', seatsTotal: 10, seatsAvailable: 10, status: 'Open', showFee: false }]));
  await settle(fixture, () => {
    const page = child<{ lookups: { courses(): unknown[]; offerings(): unknown[] } }>(fixture, HomeworkPublishComponent);
    expect(page.lookups.courses()).toHaveLength(1);
    expect(page.lookups.offerings()).toHaveLength(1);
  });
  return { fixture, http, element: fixture.nativeElement as HTMLElement, host: child<Host>(fixture, HomeworkPublishComponent), publisher: child<Publisher>(fixture, HomeworkPublishComponent) };
}

/** Blob bodies are read asynchronously, so the answers reach the signals a moment after the flush. */
async function settle(fixture: { detectChanges(): void }, check: () => void) {
  await vi.waitFor(() => {
    fixture.detectChanges();
    check();
  });
}

function publishButton(element: HTMLElement): HTMLButtonElement {
  return [...element.querySelectorAll('button')].find((b) => b.textContent?.includes('Publish homework')) as HTMLButtonElement;
}


/** Picks files in the publish form's file input, the way the browser does. */
async function chooseFiles(ctx: { fixture: { detectChanges(): void }; element: HTMLElement }, files: File[]): Promise<void> {
  const input = ctx.element.querySelector('input[aria-label="Choose worksheets to attach when the homework is published"]') as HTMLInputElement;
  Object.defineProperty(input, 'files', { value: files, configurable: true });
  input.dispatchEvent(new Event('change'));
  await vi.waitFor(() => {
    ctx.fixture.detectChanges();
    expect(ctx.element.textContent).toContain(files[0].name);
  });
}

describe('HomeworkAssignmentsPage', () => {
  it('chooses the course of the lesson it is opened from, and lists its homework', async () => {
    const ctx = await render({ courseId: 'course-9' });

    const asked = ctx.http.match((r) => r.url.includes('course-9'));
    expect(asked.length).toBeGreaterThan(0);
    asked.filter((request) => !request.cancelled).forEach((request) => request.flush(new Blob([JSON.stringify([])], { type: 'application/json' })));
  });

  it('opens the homework just published, so its worksheet can be attached at once', async () => {
    const ctx = await render();
    ctx.host.form.patchValue({ courseId: COURSE, title: 'Read chapter 3', instructions: '', dueAt: tomorrowLocal, submissionMode: AssignmentSubmissionMode.DigitalUpload, maxMarks: 10 });
    ctx.fixture.detectChanges();
    ctx.publisher.publish();
    ctx.fixture.detectChanges();
    ctx.http.expectOne((r) => r.url === `/api/Assignments?courseId=${COURSE}`).flush(blob([]));
    ctx.http.expectOne((r) => r.method === 'POST' && r.url === '/api/Assignments').flush(blob(HOMEWORK));
    await vi.waitFor(() => expect(ctx.publisher.busy()).toBe(false));
    const published = {
      id: HOMEWORK, courseId: COURSE, campusId: CAMPUS, title: 'Read chapter 3', instructions: undefined, publishedAt: new Date(), dueAt: tomorrowLocal,
      submissionMode: AssignmentSubmissionMode.DigitalUpload, maxMarks: 10, submittedCount: 0, rosterCount: 0, isClosed: false, courseName: 'Math',
      classLevel: 'Class1', sectionNames: 'A', campusName: 'Main campus', teacherName: 'Sara Teacher',
    };
    ctx.http.match((r) => r.url === `/api/Assignments?courseId=${COURSE}`).filter((request) => !request.cancelled).forEach((request) => request.flush(blob([published])));

    const page = ctx.fixture.componentInstance as unknown as { graded(): { assignment: AssignmentDto } | null };
    await vi.waitFor(() => {
      ctx.fixture.detectChanges();
      expect(page.graded()?.assignment.id).toBe(HOMEWORK);
    });
    ctx.http.match((r) => r.url.startsWith('/api/Assignments/')).filter((request) => !request.cancelled).forEach((request) => request.flush(blob([])));
  });

  it('publishes the homework with its chosen files, then attaches each file to it', async () => {
    const ctx = await render();
    ctx.host.form.patchValue({ courseId: COURSE, title: 'Read chapter 3', instructions: '', dueAt: tomorrowLocal, submissionMode: AssignmentSubmissionMode.DigitalUpload, maxMarks: 10 });
    await chooseFiles(ctx, [new File(['%PDF-1.4 sheet'], 'sheet.pdf', { type: 'application/pdf' })]);

    ctx.publisher.publish();
    ctx.fixture.detectChanges();

    ctx.http.expectOne((r) => r.method === 'POST' && r.url === '/api/Assignments').flush(blob(HOMEWORK));
    const upload = await vi.waitFor(() => ctx.http.expectOne((r) => r.method === 'POST' && r.url === `/api/Assignments/${HOMEWORK}/worksheets`));
    expect(upload.request.body).toBeInstanceOf(FormData);
    upload.flush(null);
    ctx.http.match((r) => r.url.startsWith('/api/Assignments')).filter((request) => !request.cancelled).forEach((request) => request.flush(blob([])));
  });

  it('keeps the homework published when an attachment fails, and retries only the attachment', async () => {
    const ctx = await render();
    ctx.host.form.patchValue({ courseId: COURSE, title: 'Read chapter 3', instructions: '', dueAt: tomorrowLocal, submissionMode: AssignmentSubmissionMode.DigitalUpload, maxMarks: 10 });
    await chooseFiles(ctx, [new File(['%PDF-1.4 sheet'], 'sheet.pdf', { type: 'application/pdf' })]);
    ctx.publisher.publish();
    ctx.fixture.detectChanges();

    ctx.http.expectOne((r) => r.method === 'POST' && r.url === '/api/Assignments').flush(blob(HOMEWORK));
    const failed = await vi.waitFor(() => ctx.http.expectOne((r) => r.method === 'POST' && r.url === `/api/Assignments/${HOMEWORK}/worksheets`));
    failed.flush({ title: 'Upload failed' }, { status: 500, statusText: 'Server Error' });
    await vi.waitFor(() => {
      ctx.fixture.detectChanges();
      expect(ctx.element.textContent).toContain('Retry attaching worksheets');
    });

    ctx.publisher.publish();
    ctx.fixture.detectChanges();
    ctx.http.expectNone((r) => r.method === 'POST' && r.url === '/api/Assignments');
    const retry = await vi.waitFor(() => ctx.http.expectOne((r) => r.method === 'POST' && r.url === `/api/Assignments/${HOMEWORK}/worksheets`));
    retry.flush(null);
    ctx.http.match((r) => r.url.startsWith('/api/Assignments')).filter((request) => !request.cancelled).forEach((request) => request.flush(blob([])));
  });

  it('lists the homework of every course before a course is chosen', async () => {
    const ctx = await render({}, [published()]);

    await settle(ctx.fixture, () => expect(ctx.element.textContent).toContain('Fractions worksheet'));
    expect(ctx.element.textContent).toContain('Showing the newest homework of all your courses');
  });

  it('forgets the form was submitted after publishing, so the emptied fields show no errors', async () => {
    const ctx = await render();
    ctx.host.form.patchValue({ courseId: COURSE, title: 'Read chapter 3', dueAt: tomorrowLocal });
    ctx.fixture.detectChanges();
    publishButton(ctx.element).click();
    ctx.fixture.detectChanges();
    ctx.http.expectOne((r) => r.method === 'POST' && r.url === '/api/Assignments').flush(blob(HOMEWORK));
    await vi.waitFor(() => expect(ctx.publisher.busy()).toBe(false));
    ctx.fixture.detectChanges();

    expect(ctx.element.textContent).not.toContain('This field is required.');
    ctx.http.match((r) => r.url.startsWith('/api/Assignments')).forEach((request) => { if (!request.cancelled) request.flush(blob([])); });
  });

  it('lists the homework already published to the chosen course', async () => {
    const ctx = await render();
    ctx.host.form.patchValue({ courseId: COURSE });
    ctx.fixture.detectChanges();

    const list = ctx.http.expectOne((r) => r.url === `/api/Assignments?courseId=${COURSE}`);
    list.flush(
      blob([
        {
          id: '0190f3a0-0000-7000-8000-000000000020',
          courseId: COURSE,
          campusId: CAMPUS,
          title: 'Fractions worksheet',
          instructions: null,
          publishedAt: new Date().toISOString(),
          dueAt: TOMORROW.toISOString(),
          submissionMode: 'DigitalUpload',
          maxMarks: 10,
        },
      ])
    );
    await settle(ctx.fixture, () => expect(ctx.element.textContent).toContain('Fractions worksheet'));
  });

  it('publishes the form with the campus of the course class and sends no request for a past due date', async () => {
    const ctx = await render();
    ctx.host.form.patchValue({ courseId: COURSE, title: 'Read chapter 3', dueAt: '2001-01-01T09:00', submissionMode: AssignmentSubmissionMode.DigitalUpload });
    ctx.host.form.markAllAsTouched();
    ctx.fixture.detectChanges();
    ctx.http.match((r) => r.url.startsWith('/api/Assignments')).filter((request) => !request.cancelled).forEach((request) => request.flush(blob([])));

    expect(ctx.host.form.valid).toBe(false);
    expect(publishButton(ctx.element).disabled).toBe(true);
    ctx.http.expectNone((r) => r.method === 'POST');
  });

  it('sends the publish command when the form is valid, with the campus, title and due date', async () => {
    const ctx = await render();
    ctx.host.form.patchValue({
      courseId: COURSE,
      title: '  Read chapter 3  ',
      instructions: '',
      dueAt: tomorrowLocal,
      submissionMode: AssignmentSubmissionMode.DigitalUpload,
      maxMarks: 10,
    });
    ctx.fixture.detectChanges();
    ctx.publisher.publish();
    ctx.fixture.detectChanges();

    ctx.http.expectOne((r) => r.url === `/api/Assignments?courseId=${COURSE}`).flush(blob([]));
    const post = ctx.http.expectOne((r) => r.method === 'POST' && r.url === '/api/Assignments');
    const sent = JSON.parse(post.request.body as string) as Record<string, unknown>;
    expect(sent['campusId']).toBe(CAMPUS);
    expect(sent['courseId']).toBe(COURSE);
    expect(sent['title']).toBe('Read chapter 3');
    expect(sent['maxMarks']).toBe(10);
    expect(sent['instructions']).toBeUndefined();
    post.flush(blob('0190f3a0-0000-7000-8000-000000000021'));
    await vi.waitFor(() => expect(ctx.publisher.busy()).toBe(false));
    ctx.http.match((r) => r.url.startsWith('/api/Assignments')).filter((request) => !request.cancelled).forEach((request) => request.flush(blob([])));
  });
  describe('grading', () => {
    const homework = () =>
      new AssignmentDto({
        id: HOMEWORK,
        courseId: COURSE,
        campusId: CAMPUS,
        title: 'Fractions worksheet',
        instructions: undefined,
        publishedAt: new Date(),
        dueAt: new Date(Date.now() + 86_400_000),
        submissionMode: AssignmentSubmissionMode.DigitalUpload,
        maxMarks: 10,
        submittedCount: 1,
        rosterCount: 2,
        isClosed: false,
        courseName: 'Math',
        classLevel: 'Class1',
        sectionNames: 'A',
        campusName: 'Main campus',
        teacherName: 'Sara Teacher',
      });

    const roster = [
      { studentId: ALI, firstName: 'Ali', lastName: 'Khan', rollNumber: '12A', score: 7, feedback: 'Good', submittedAt: new Date('2026-12-22T10:00:00Z'), files: [{ id: 'f1', fileName: 'ali.pdf', contentType: 'application/pdf', sizeBytes: 10 }], completion: undefined, isLate: false },
      { studentId: SARA, firstName: 'Sara', lastName: 'Ahmed', rollNumber: undefined, score: undefined, feedback: undefined, submittedAt: undefined, files: [], completion: undefined, isLate: false },
    ];

    async function openRoster() {
      const ctx = await render();
      openGrading(ctx.fixture, homework());
      ctx.http.expectOne(`/api/Assignments/${HOMEWORK}/submissions`).flush(blob(roster));
      await vi.waitFor(() => {
        ctx.fixture.detectChanges();
        expect(ctx.element.textContent).toContain('Sara Ahmed');
      });
      return ctx;
    }

    function rowOf(element: HTMLElement, name: string): HTMLElement {
      return [...element.querySelectorAll('tbody tr')].find((tr) => tr.textContent?.includes(name)) as HTMLElement;
    }

    /** The file download buttons of a roster row, leaving out the grade button. */
    function fileButtons(row: HTMLElement): HTMLButtonElement[] {
      return [...row.querySelectorAll('button')].filter((b) => b.textContent?.trim() !== 'Save grade');
    }

    it('shows every student of the class with the grade already saved', async () => {
      const ctx = await openRoster();

      expect(rowOf(ctx.element, 'Ali Khan').querySelector('input')?.value).toBe('7');
      expect(rowOf(ctx.element, 'Sara Ahmed').querySelector('input')?.value).toBe('');
    });

    it('shows the roll number of each student, or a dash when none is given', async () => {
      const ctx = await openRoster();

      expect(rowOf(ctx.element, 'Ali Khan').querySelector('td')?.textContent?.trim()).toBe('12A');
      expect(rowOf(ctx.element, 'Sara Ahmed').querySelector('td')?.textContent?.trim()).toBe('—');
    });

    it('shows when each student handed in and offers the file only where one was uploaded', async () => {
      const ctx = await openRoster();

      const ali = rowOf(ctx.element, 'Ali Khan');
      expect(ali.textContent).not.toContain('Not handed in');
      expect(ali.textContent).toContain('ali.pdf');
      const sara = rowOf(ctx.element, 'Sara Ahmed');
      expect(sara.textContent).toContain('Not handed in');
      expect(fileButtons(sara).length).toBe(0);
      expect(sara.textContent).toContain('No file');
      expect(fileButtons(ali).map((b) => b.textContent?.trim())).toEqual(['ali.pdf']);
    });

    it('saves a score within the maximum marks and sends the grade to the server', async () => {
      const ctx = await openRoster();
      const input = rowOf(ctx.element, 'Sara Ahmed').querySelector('input') as HTMLInputElement;
      input.value = '8';
      input.dispatchEvent(new Event('input'));
      ctx.fixture.detectChanges();

      (rowOf(ctx.element, 'Sara Ahmed').querySelector('button') as HTMLButtonElement).click();

      const put = ctx.http.expectOne((r) => r.method === 'PUT' && r.url === '/api/Assignments/grade');
      const sent = JSON.parse(put.request.body as string) as Record<string, unknown>;
      expect(sent['assignmentId']).toBe(HOMEWORK);
      expect(sent['studentId']).toBe(SARA);
      expect(sent['score']).toBe(8);
      put.flush(null, { status: 204, statusText: 'No Content' });
    });

    it('refuses a score above the maximum marks before any request is sent', async () => {
      const ctx = await openRoster();
      const input = rowOf(ctx.element, 'Sara Ahmed').querySelector('input') as HTMLInputElement;
      input.value = '11';
      input.dispatchEvent(new Event('input'));
      ctx.fixture.detectChanges();

      expect(rowOf(ctx.element, 'Sara Ahmed').textContent).toContain('The score is between zero and the maximum marks.');
      expect((rowOf(ctx.element, 'Sara Ahmed').querySelector('button') as HTMLButtonElement).disabled).toBe(true);
      ctx.http.expectNone((r) => r.method === 'PUT');
    });

    it('marks the verdict on a student\'s homework and keeps the score shown for that student', async () => {
      const ctx = await openRoster();
      const ali = AssignmentSubmissionDto.fromJS(roster[0]);
      child<{ markCompletion(r: AssignmentSubmissionDto, c: HomeworkCompletion): void }>(ctx.fixture, HomeworkRosterComponent)
        .markCompletion(ali, HomeworkCompletion.Incomplete);

      const put = ctx.http.expectOne((r) => r.method === 'PUT' && r.url === '/api/Assignments/completion');
      const sent = JSON.parse(put.request.body as string) as Record<string, unknown>;
      expect(sent['assignmentId']).toBe(HOMEWORK);
      expect(sent['studentId']).toBe(ALI);
      expect(sent['completion']).toBe('Incomplete');
      put.flush(null, { status: 204, statusText: 'No Content' });
      await vi.waitFor(() => {
        ctx.fixture.detectChanges();
        expect(rowOf(ctx.element, 'Ali Khan').querySelector('input')?.value).toBe('7');
      });
    });

    it('shows a late tag only on work handed in after the due date', async () => {
      const ctx = await openRoster();
      const late = [{ ...roster[0], isLate: true }, roster[1]];
      child<{ roster: { set(v: unknown): void } }>(ctx.fixture, HomeworkRosterComponent).roster.set(late.map((r) => AssignmentSubmissionDto.fromJS(r)));
      ctx.fixture.detectChanges();

      expect(rowOf(ctx.element, 'Ali Khan').textContent).toContain('Handed in late');
      expect(rowOf(ctx.element, 'Sara Ahmed').textContent).not.toContain('Handed in late');
    });
  });
});

/** One published homework as the list returns it. */
function published(overrides: Partial<Record<string, unknown>> = {}) {
  return {
    id: HOMEWORK,
    courseId: COURSE,
    campusId: CAMPUS,
    title: 'Fractions worksheet',
    instructions: 'Solve questions 1 to 10.',
    publishedAt: new Date(Date.now() - 60 * 60 * 1000).toISOString(),
    dueAt: TOMORROW.toISOString(),
    submissionMode: 'DigitalUpload',
    maxMarks: 10,
    submittedCount: 0,
    rosterCount: 2,
    isClosed: false,
    courseName: 'Math',
    classLevel: 'Class1',
    sectionNames: 'A, B',
    campusName: 'Main campus',
    teacherName: 'Sara Teacher',
    ...overrides,
  };
}

function buttonWithText(element: HTMLElement, text: string): HTMLButtonElement {
  return [...element.querySelectorAll('button')].find((b) => b.textContent?.trim() === text) as HTMLButtonElement;
}

/** Opens the actions menu of the first row and picks one of its items (the menu is drawn outside the page element). */
function rowAction(ctx: { fixture: { detectChanges(): void }; element: HTMLElement }, action: string): void {
  buttonWithText(ctx.element, 'Actions').click();
  ctx.fixture.detectChanges();
  buttonWithText(document.body, action).click();
  ctx.fixture.detectChanges();
}

/** Shows the list of one course with the given homework rows, and returns the context. */
async function renderListOf(rows: unknown[]) {
  const ctx = await render();
  ctx.host.form.patchValue({ courseId: COURSE });
  ctx.fixture.detectChanges();
  ctx.http.expectOne((r) => r.url === `/api/Assignments?courseId=${COURSE}`).flush(blob(rows));
  await settle(ctx.fixture, () => expect(ctx.element.textContent).toContain('Fractions worksheet'));
  return ctx;
}

describe('HomeworkAssignmentsPage list filters and edit', () => {
  it('filters the list by status and by the due-date range', async () => {
    const closed = published({ id: '0190f3a0-0000-7000-8000-000000000021', title: 'Closed worksheet', isClosed: true, dueAt: new Date(Date.now() + 10 * 24 * 60 * 60 * 1000).toISOString() });
    const ctx = await renderListOf([published(), closed]);
    const page = child<{ statusFilter: { set(v: string): void }; dueTo: { set(v: string): void } }>(ctx.fixture, HomeworkListComponent);

    page.statusFilter.set('open');
    await settle(ctx.fixture, () => {
      expect(ctx.element.textContent).toContain('Fractions worksheet');
      expect(ctx.element.textContent).not.toContain('Closed worksheet');
    });

    page.statusFilter.set('all');
    page.dueTo.set(TOMORROW.toISOString().slice(0, 10));
    await settle(ctx.fixture, () => {
      expect(ctx.element.textContent).toContain('Fractions worksheet');
      expect(ctx.element.textContent).not.toContain('Closed worksheet');
    });
  });

  it('filters the list by campus, grade and section, and subject', async () => {
    const other = published({ id: '0190f3a0-0000-7000-8000-000000000022', title: 'Science lab', courseName: 'Science', classLevel: 'Class2', sectionNames: 'C', campusName: 'North campus' });
    const ctx = await renderListOf([published(), other]);
    const page = child<{
      campusFilter: { set(v: string): void };
      gradeSectionFilter: { set(v: string): void };
      subjectFilter: { set(v: string): void };
    }>(ctx.fixture, HomeworkListComponent);

    page.campusFilter.set('North campus');
    await settle(ctx.fixture, () => {
      expect(ctx.element.textContent).toContain('Science lab');
      expect(ctx.element.textContent).not.toContain('Fractions worksheet');
    });

    page.campusFilter.set('');
    page.gradeSectionFilter.set('Class1 / A, B');
    await settle(ctx.fixture, () => {
      expect(ctx.element.textContent).toContain('Fractions worksheet');
      expect(ctx.element.textContent).not.toContain('Science lab');
    });

    page.gradeSectionFilter.set('');
    page.subjectFilter.set('Science');
    await settle(ctx.fixture, () => {
      expect(ctx.element.textContent).toContain('Science lab');
      expect(ctx.element.textContent).not.toContain('Fractions worksheet');
    });
  });

  it('shows the subject, grade and sections, teacher and campus on every row', async () => {
    const ctx = await renderListOf([published()]);

    const row = ctx.element.querySelector('tbody tr') as HTMLElement;
    expect(row.textContent).toContain('Math');
    expect(row.textContent).toContain('Class1 / A, B');
    expect(row.textContent).toContain('Sara Teacher');
    expect(row.textContent).toContain('Main campus');
  });

  it('shows the status and the publish time of each homework in the list', async () => {
    const ctx = await renderListOf([published({ isClosed: true })]);

    expect(ctx.element.textContent).toContain('Closed');
    expect(ctx.element.textContent).toContain('Published');
  });

  it('refuses an edited due date before the publish time, before any request is sent', async () => {
    const ctx = await renderListOf([published()]);
    rowAction(ctx, 'Edit');

    const yesterday = new Date(Date.now() - 2 * 24 * 60 * 60 * 1000);
    const pad = (n: number) => String(n).padStart(2, '0');
    const due = ctx.element.querySelector<HTMLInputElement>('.mm-hw__form input[formcontrolname="dueAt"]') as HTMLInputElement;
    due.value = `${yesterday.getFullYear()}-${pad(yesterday.getMonth() + 1)}-${pad(yesterday.getDate())}T09:00`;
    due.dispatchEvent(new Event('input'));
    due.dispatchEvent(new Event('blur'));
    ctx.fixture.detectChanges();

    expect(ctx.element.textContent).toContain('cannot be before the time the homework was published');
    expect(buttonWithText(ctx.element, 'Save changes').disabled).toBe(true);
    ctx.http.match((r) => r.method === 'POST').forEach((r) => expect(r.request.url).not.toBe('/api/Assignments/update'));
  });

  it('sends the edited title, instructions and due time to the update endpoint, then shows the list again', async () => {
    const ctx = await renderListOf([published()]);
    rowAction(ctx, 'Edit');

    const title = ctx.element.querySelector<HTMLInputElement>('.mm-hw__form input[formcontrolname="title"]') as HTMLInputElement;
    title.value = 'Fractions worksheet, part 2';
    title.dispatchEvent(new Event('input'));
    ctx.fixture.detectChanges();
    buttonWithText(ctx.element, 'Save changes').click();

    const update = ctx.http.expectOne('/api/Assignments/update');
    expect(update.request.method).toBe('POST');
    const sent = JSON.parse(update.request.body as string) as Record<string, unknown>;
    expect(sent['assignmentId']).toBe(HOMEWORK);
    expect(sent['title']).toBe('Fractions worksheet, part 2');
    expect(sent['instructions']).toBe('Solve questions 1 to 10.');
    update.flush(null);

    ctx.http.expectOne((r) => r.url === `/api/Assignments?courseId=${COURSE}`).flush(blob([published({ title: 'Fractions worksheet, part 2' })]));
    await settle(ctx.fixture, () => expect(ctx.element.textContent).toContain('Fractions worksheet, part 2'));
  });

  it('lists the worksheets of the homework and sends an attached PDF to the worksheet endpoint', async () => {
    const ctx = await renderListOf([published()]);
    openGrading(ctx.fixture, published() as unknown as AssignmentDto);
    ctx.http.expectOne(`/api/Assignments/${HOMEWORK}/submissions`).flush(blob([]));
    ctx.http
      .expectOne(`/api/Assignments/${HOMEWORK}/worksheets`)
      .flush(blob([{ id: 'w1', fileName: 'Fractions sheet.pdf', contentType: 'application/pdf', sizeBytes: 10 }]));
    await settle(ctx.fixture, () => expect(ctx.element.textContent).toContain('Fractions sheet.pdf'));

    const input = ctx.element.querySelector('input[aria-label="Choose a worksheet to attach to this homework"]') as HTMLInputElement;
    Object.defineProperty(input, 'files', { value: [new File(['%PDF-1.4 sheet'], 'sheet.pdf', { type: 'application/pdf' })], configurable: true });
    input.dispatchEvent(new Event('change'));

    const post = await vi.waitFor(() => ctx.http.expectOne((r) => r.method === 'POST' && r.url === `/api/Assignments/${HOMEWORK}/worksheets`));
    expect(post.request.body).toBeInstanceOf(FormData);
    post.flush(null);
  });

  it('refuses a worksheet that is not a PDF, PNG, JPEG or WebP file, before any request is sent', async () => {
    const ctx = await renderListOf([published()]);
    openGrading(ctx.fixture, published() as unknown as AssignmentDto);
    ctx.http.expectOne(`/api/Assignments/${HOMEWORK}/submissions`).flush(blob([]));
    ctx.http.expectOne(`/api/Assignments/${HOMEWORK}/worksheets`).flush(blob([]));
    await settle(ctx.fixture, () => expect(ctx.element.querySelector('input[type="file"]')).not.toBeNull());

    const input = ctx.element.querySelector('input[aria-label="Choose a worksheet to attach to this homework"]') as HTMLInputElement;
    Object.defineProperty(input, 'files', { value: [new File(['plain text'], 'notes.txt', { type: 'text/plain' })], configurable: true });
    input.dispatchEvent(new Event('change'));

    await settle(ctx.fixture, () => expect(ctx.element.textContent).toContain('Attach a PDF, PNG, JPEG or WebP file.'));
    expect(ctx.http.match((r) => r.method === 'POST')).toHaveLength(0);
  });

  it('shows the assignment instructions on the grading screen', async () => {
    const ctx = await renderListOf([published()]);
    openGrading(ctx.fixture, published() as unknown as AssignmentDto);
    ctx.http.expectOne(`/api/Assignments/${HOMEWORK}/submissions`).flush(blob([]));

    await settle(ctx.fixture, () => expect(ctx.element.textContent).toContain('Solve questions 1 to 10.'));
  });
});
