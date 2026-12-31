import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Type } from '@angular/core';
import { By } from '@angular/platform-browser';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { describe, expect, it, vi } from 'vitest';
import { AccessRight, API_BASE_URL, AssignmentDto, AssignmentSubmissionDto, AssignmentSubmissionMode, HomeworkCompletion } from '../../web-api-client';
import { HomeworkAssignmentsPage } from './homework-assignments.page';
import { HomeworkListComponent } from './homework-list.component';
import { HomeworkRosterComponent } from './homework-roster.component';
import { filterColumn } from '../../shared/testing/column-filter';
import { answerQuestion, openedDialog, provideRights } from '../../shared/testing/form-test-helpers';
import { buttonWithText as findButton } from '../../shared/testing/http-test-helpers';

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const COURSE = '0190f3a0-0000-7000-8000-000000000001';
const OFFERING = '0190f3a0-0000-7000-8000-000000000002';
const CAMPUS = '0190f3a0-0000-7000-8000-000000000003';
const HOMEWORK = '0190f3a0-0000-7000-8000-000000000020';
const ALI = '0190f3a0-0000-7000-8000-000000000011';
const SARA = '0190f3a0-0000-7000-8000-000000000012';

const TOMORROW = new Date(Date.now() + 24 * 60 * 60 * 1000);

/** The instance of a component drawn inside the page. */
function child<T>(fixture: ComponentFixture<unknown>, component: Type<unknown>): T {
  return fixture.debugElement.query(By.directive(component)).componentInstance as T;
}

/** Opens a homework for grading and draws the panel, which then asks for what it shows. */
function openGrading(fixture: ComponentFixture<HomeworkAssignmentsPage>, assignment: AssignmentDto): void {
  (fixture.componentInstance as unknown as { openGrading(a: AssignmentDto): void }).openGrading(assignment);
  fixture.detectChanges();
}

async function render(query: Record<string, string> = {}, rows: unknown[] = [], rights: readonly AccessRight[] = Object.values(AccessRight)) {
  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      provideRouter([]),
      provideRights(...rights),
      { provide: API_BASE_URL, useValue: '' },
      { provide: ActivatedRoute, useValue: { snapshot: { queryParamMap: convertToParamMap(query) } } },
    ],
  });
  const fixture = TestBed.createComponent(HomeworkAssignmentsPage);
  const http = TestBed.inject(HttpTestingController);
  fixture.detectChanges();
  http.expectOne(query['courseId'] ? `/api/Assignments?courseId=${query['courseId']}` : '/api/Assignments').flush(blob(rows));
  http.expectOne((r) => r.url.startsWith('/api/Courses')).flush(blob([{ id: COURSE, name: 'Math', classOfferingId: OFFERING, teacherId: 't' }]));
  const page = fixture.componentInstance as unknown as { list(): unknown[] | null; lookups: { courses(): unknown[] } };
  await settle(fixture, () => {
    expect(page.list()).toHaveLength(rows.length);
    expect(page.lookups.courses()).toHaveLength(1);
  });
  return { fixture, http, element: fixture.nativeElement as HTMLElement };
}

/** Blob bodies are read asynchronously, so the answers reach the signals a moment after the flush. */
async function settle(fixture: { detectChanges(): void }, check: () => void) {
  await vi.waitFor(() => {
    fixture.detectChanges();
    check();
  });
}

describe('HomeworkAssignmentsPage', () => {
  it('lists the homework of the lesson\'s course it is opened from, and publishes to that course', async () => {
    const ctx = await render({ courseId: COURSE }, [published()]);

    expect(ctx.element.textContent).toContain('Fractions worksheet');
    expect(ctx.element.textContent).not.toContain('Showing the newest homework of all your courses');
    expect(ctx.element.querySelector('a[href^="/homework/new"]')!.getAttribute('href')).toBe(`/homework/new?courseId=${COURSE}`);
  });

  it('opens the homework just published, so its worksheet can be attached at once', async () => {
    const ctx = await render({ courseId: COURSE, open: HOMEWORK }, [published()]);

    ctx.http.expectOne(`/api/Assignments/${HOMEWORK}/submissions`).flush(blob([]));
    ctx.http.expectOne(`/api/Assignments/${HOMEWORK}/worksheets`).flush(blob([]));
    expect(ctx.element.querySelector('app-homework-grading h2')!.textContent).toContain('Fractions worksheet');
  });

  it('lists the homework of the course chosen in the filter', async () => {
    const ctx = await render();
    ctx.element.querySelector<HTMLElement>('app-homework-list mat-select')!.click();
    ctx.fixture.detectChanges();
    [...document.querySelectorAll<HTMLElement>('mat-option')].find((option) => option.textContent?.trim() === 'Math')!.click();
    ctx.fixture.detectChanges();

    ctx.http.expectOne(`/api/Assignments?courseId=${COURSE}`).flush(blob([published()]));
    await settle(ctx.fixture, () => expect(ctx.element.textContent).toContain('Fractions worksheet'));
  });

  it.each([
    ['Create', [AccessRight.View, AccessRight.Create], 1, 0, ['View submissions']],
    ['Edit', [AccessRight.View, AccessRight.Edit], 0, 1, ['View submissions', 'Close', 'Archive']],
    ['View only', [AccessRight.View], 0, 0, ['View submissions']],
  ])('offers what the %s right allows', async (_, rights, publish, edit, menu) => {
    const ctx = await render({}, [published()], rights);

    expect(ctx.element.querySelectorAll('a[href="/homework/new"]')).toHaveLength(publish);
    expect(ctx.element.querySelectorAll('button[aria-label="Edit Fractions worksheet"]')).toHaveLength(edit);
    buttonWithText(ctx.element, 'Actions').click();
    ctx.fixture.detectChanges();
    expect([...document.querySelectorAll('[mat-menu-item]')].map((item) => item.textContent!.trim())).toEqual(menu);
  });

  it('lists the homework of every course before a course is chosen', async () => {
    const ctx = await render({}, [published()]);

    await settle(ctx.fixture, () => expect(ctx.element.textContent).toContain('Fractions worksheet'));
    expect(ctx.element.textContent).toContain('Showing the newest homework of all your courses');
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

const buttonWithText = (element: HTMLElement, text: string) => findButton(element, text) as HTMLButtonElement;

/** Opens the actions menu of the first row and picks one of its items (the menu is drawn outside the page element). */
function rowAction(ctx: { fixture: { detectChanges(): void }; element: HTMLElement }, action: string): void {
  buttonWithText(ctx.element, 'Actions').click();
  ctx.fixture.detectChanges();
  buttonWithText(document.body, action).click();
  ctx.fixture.detectChanges();
}

/** Shows the list of one course with the given homework rows, and returns the context. */
const renderListOf = (rows: unknown[]) => render({ courseId: COURSE }, rows);

describe('HomeworkAssignmentsPage list filters and edit', () => {
  it('filters the list by status and by the due-date range', async () => {
    const closed = published({ id: '0190f3a0-0000-7000-8000-000000000021', title: 'Closed worksheet', isClosed: true, dueAt: new Date(Date.now() + 10 * 24 * 60 * 60 * 1000).toISOString() });
    const ctx = await renderListOf([published(), closed]);
    const page = child<{ dueTo: { set(v: string): void } }>(ctx.fixture, HomeworkListComponent);

    await filterColumn(ctx.fixture, 'Status', 'Open');
    await settle(ctx.fixture, () => {
      expect(ctx.element.textContent).toContain('Fractions worksheet');
      expect(ctx.element.textContent).not.toContain('Closed worksheet');
    });

    await filterColumn(ctx.fixture, 'Status');
    page.dueTo.set(TOMORROW.toISOString().slice(0, 10));
    await settle(ctx.fixture, () => {
      expect(ctx.element.textContent).toContain('Fractions worksheet');
      expect(ctx.element.textContent).not.toContain('Closed worksheet');
    });
  });

  it('filters the list by campus, grade and section, and subject', async () => {
    const other = published({ id: '0190f3a0-0000-7000-8000-000000000022', title: 'Science lab', courseName: 'Science', classLevel: 'Class2', sectionNames: 'C', campusName: 'North campus' });
    const ctx = await renderListOf([published(), other]);

    await filterColumn(ctx.fixture, 'Campus', 'North campus');
    await settle(ctx.fixture, () => {
      expect(ctx.element.textContent).toContain('Science lab');
      expect(ctx.element.textContent).not.toContain('Fractions worksheet');
    });

    await filterColumn(ctx.fixture, 'Campus');
    await filterColumn(ctx.fixture, 'Grade / Section', 'Class1 / A, B');
    await settle(ctx.fixture, () => {
      expect(ctx.element.textContent).toContain('Fractions worksheet');
      expect(ctx.element.textContent).not.toContain('Science lab');
    });

    await filterColumn(ctx.fixture, 'Grade / Section');
    await filterColumn(ctx.fixture, 'Subject', 'Science');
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

  it('edits the homework in a dialog named for its row, then shows the list again', async () => {
    const ctx = await renderListOf([published()]);
    ctx.element.querySelector<HTMLButtonElement>('button[aria-label="Edit Fractions worksheet"]')!.click();
    const dialog = await openedDialog('app-homework-edit-dialog');
    dialog.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();

    ctx.http.expectOne('/api/Assignments/update').flush(null);

    const list = await vi.waitFor(() => ctx.http.expectOne(`/api/Assignments?courseId=${COURSE}`));
    list.flush(blob([published({ title: 'Fractions worksheet, part 2' })]));
    await settle(ctx.fixture, () => expect(ctx.element.textContent).toContain('Fractions worksheet, part 2'));
  });

  it.each([
    ['Close', 'Close homework', '/api/Assignments/close'],
    ['Archive', 'Archive homework', '/api/Assignments/archive'],
  ])('%s asks first, naming the homework, and only then does it', async (action, confirm, url) => {
    const ctx = await renderListOf([published()]);

    rowAction(ctx, action);
    await answerQuestion('Fractions worksheet', 'Cancel');
    ctx.http.expectNone(url);

    rowAction(ctx, action);
    await answerQuestion('Fractions worksheet', confirm);
    const request = await vi.waitFor(() => ctx.http.expectOne(url));
    expect(JSON.parse(request.request.body as string)).toEqual({ assignmentId: HOMEWORK });
    request.flush(null, { status: 204, statusText: 'No Content' });
    await vi.waitFor(() => ctx.http.expectOne(`/api/Assignments?courseId=${COURSE}`));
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
