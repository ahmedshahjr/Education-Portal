import { HttpTestingController } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { configureStudentPortalTesting, expectScreenToShow, jsonBody } from '../student-portal/student-portal.testing';
import { StudentHomeworkPage } from './student-homework.page';

describe('StudentHomeworkPage', () => {
  it('shows each assignment with its course and how it is submitted', async () => {
    configureStudentPortalTesting();
    const fixture = TestBed.createComponent(StudentHomeworkPage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/StudentPortal/me/homework').flush(
      jsonBody([
        {
          id: '0190f3a0-0000-7000-8000-000000000003',
          courseId: '0190f3a0-0000-7000-8000-000000000004',
          courseName: 'Math',
          campusId: '0190f3a0-0000-7000-8000-000000000005',
          title: 'Fractions worksheet',
          instructions: 'Solve questions 1 to 10.',
          publishedAt: '2026-12-21T09:00:00Z',
          dueAt: '2099-12-24T09:00:00Z',
          submissionMode: 'DigitalUpload',
          submittedAt: null,
          status: 'Pending',
          score: null,
          maxMarks: null,
          feedback: null,
        },
      ])
    );

    await expectScreenToShow(fixture, 'Fractions worksheet');
    const element = fixture.nativeElement as HTMLElement;
    expect(element.textContent).toContain('Math');
    expect(element.textContent).toContain('Upload online');
  });

  it('shows the empty state when no homework is published', async () => {
    configureStudentPortalTesting();
    const fixture = TestBed.createComponent(StudentHomeworkPage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/StudentPortal/me/homework').flush(jsonBody([]));

    await expectScreenToShow(fixture, 'No homework yet');
  });

  it('shows the load error with a retry', async () => {
    configureStudentPortalTesting();
    const fixture = TestBed.createComponent(StudentHomeworkPage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/StudentPortal/me/homework').flush(jsonBody({ title: 'Forbidden', status: 403 }), { status: 403, statusText: 'Forbidden' });

    await expectScreenToShow(fixture, 'Your homework could not be loaded');
  });

  it('offers no hand-in and takes no file once the due date has passed', async () => {
    configureStudentPortalTesting();
    const fixture = TestBed.createComponent(StudentHomeworkPage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    const assignmentId = '0190f3a0-0000-7000-8000-000000000003';
    http.expectOne('/api/StudentPortal/me/homework').flush(jsonBody([{ ...digitalHomework(assignmentId), dueAt: '2020-01-01T09:00:00Z', status: 'Overdue' }]));
    await expectScreenToShow(fixture, 'Fractions worksheet');

    const element = fixture.nativeElement as HTMLElement;
    expect(element.textContent).not.toContain('Mark as handed in');
    expect(element.querySelector<HTMLInputElement>('input[type="file"]')?.disabled).toBe(true);
  });

  it('sends the hand-in for the assignment when the student marks it', async () => {
    configureStudentPortalTesting();
    const fixture = TestBed.createComponent(StudentHomeworkPage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    const assignmentId = '0190f3a0-0000-7000-8000-000000000003';
    http.expectOne('/api/StudentPortal/me/homework').flush(jsonBody([digitalHomework(assignmentId)]));
    await expectScreenToShow(fixture, 'Fractions worksheet');

    const button = markAsHandedIn(fixture);
    button.click();

    const hand = http.expectOne(`/api/StudentPortal/me/homework/${assignmentId}/submit`);
    expect(hand.request.method).toBe('POST');
    hand.flush(null);
  });

  it('shows the hand-in time and no hand-in button once the work is handed in', async () => {
    configureStudentPortalTesting();
    const fixture = TestBed.createComponent(StudentHomeworkPage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    const assignmentId = '0190f3a0-0000-7000-8000-000000000003';
    http.expectOne('/api/StudentPortal/me/homework').flush(
      jsonBody([{ ...digitalHomework(assignmentId), submittedAt: '2026-12-22T10:00:00Z' }])
    );

    await expectScreenToShow(fixture, 'Handed in on');
    const element = fixture.nativeElement as HTMLElement;
    expect([...element.querySelectorAll('button')].some((b) => b.textContent?.includes('Mark as handed in'))).toBe(false);
  });

  it('refuses a file that is too large before sending anything', async () => {
    configureStudentPortalTesting();
    const fixture = TestBed.createComponent(StudentHomeworkPage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/StudentPortal/me/homework').flush(jsonBody([digitalHomework('0190f3a0-0000-7000-8000-000000000003')]));
    await expectScreenToShow(fixture, 'Fractions worksheet');

    const big = new File(['%PDF-1.4'], 'big.pdf', { type: 'application/pdf' });
    Object.defineProperty(big, 'size', { value: 10 * 1024 * 1024 + 1 });
    await chooseFile(fixture, big);

    await expectScreenToShow(fixture, 'The file is larger than 10 MB.');
    expect(http.match((request) => request.method === 'POST')).toEqual([]);
  });

  it('refuses a file that is not a PDF, PNG, JPEG or WebP before sending anything', async () => {
    const { fixture, http } = await openDigitalHomework();

    await chooseFile(fixture, new File(['MZ fake program'], 'virus.exe', { type: 'application/octet-stream' }));

    await expectScreenToShow(fixture, 'Upload a PDF, PNG, JPEG or WebP file.');
    expect(http.match((request) => request.method === 'POST')).toEqual([]);
  });

  it('refuses a Word document, even when it is a valid zip archive', async () => {
    const { fixture, http } = await openDigitalHomework();

    await chooseFile(fixture, new File([zipWithEntry('word/document.xml')], 'essay.docx', { type: WORD_TYPE }));

    await expectScreenToShow(fixture, 'Upload a PDF, PNG, JPEG or WebP file.');
    expect(http.match((request) => request.method === 'POST')).toEqual([]);
  });

  it('uploads a PDF as a form to the assignment and reloads the list', async () => {
    const { fixture, http, assignmentId } = await openDigitalHomework();

    await chooseFile(fixture, new File(['%PDF-1.4 homework'], 'work.pdf', { type: 'application/pdf' }));

    const upload = http.expectOne(`/api/StudentPortal/me/homework/${assignmentId}/file`);
    expect(upload.request.method).toBe('POST');
    expect((upload.request.body as FormData).get('File')).toBeInstanceOf(File);
    upload.flush(null);
    const listRequests = http.match(`/api/StudentPortal/me/homework/${assignmentId}/files`);
    expect(listRequests.length).toBeGreaterThan(0);
    listRequests.forEach((request) => request.flush(jsonBody([])));
  });

  it('downloads the student\'s own file for the assignment', async () => {
    configureStudentPortalTesting();
    const fixture = TestBed.createComponent(StudentHomeworkPage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    const assignmentId = '0190f3a0-0000-7000-8000-000000000003';
    http.expectOne('/api/StudentPortal/me/homework').flush(jsonBody([digitalHomework(assignmentId)]));
    await expectScreenToShow(fixture, 'Fractions worksheet');
    const revokeObjectUrl = vi.fn();
    const originalCreate = URL.createObjectURL;
    const originalRevoke = URL.revokeObjectURL;
    URL.createObjectURL = vi.fn(() => 'blob:homework');
    URL.revokeObjectURL = revokeObjectUrl;
    const downloads: string[] = [];
    const click = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(function (this: HTMLAnchorElement) {
      downloads.push(this.download);
    });

    try {
      http.expectOne(`/api/StudentPortal/me/homework/${assignmentId}/files`).flush(jsonBody([
        { id: '0190f3a0-0000-7000-8000-000000000010', fileName: 'work.pdf', contentType: 'application/pdf', sizeBytes: 9 },
      ]));
      await expectScreenToShow(fixture, 'work.pdf');
      const button = [...(fixture.nativeElement as HTMLElement).querySelectorAll('button')].find((b) => b.textContent?.includes('work.pdf')) as HTMLButtonElement;
      button.click();
      http.expectOne(`/api/StudentPortal/me/homework/${assignmentId}/files/0190f3a0-0000-7000-8000-000000000010`).flush(new Blob(['%PDF-1.4'], { type: 'application/pdf' }), {
        headers: { 'Content-Disposition': 'attachment; filename=work.pdf' },
      });

      expect(downloads).toEqual(['work.pdf']);
      expect(revokeObjectUrl).toHaveBeenCalledWith('blob:homework');
    } finally {
      click.mockRestore();
      URL.createObjectURL = originalCreate;
      URL.revokeObjectURL = originalRevoke;
    }
  });
  it('shows each status badge, with the grade the student received or that it is not marked yet', async () => {
    configureStudentPortalTesting();
    const fixture = TestBed.createComponent(StudentHomeworkPage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/StudentPortal/me/homework').flush(
      jsonBody([
        homeworkOf('0190f3a0-0000-7000-8000-000000000011', 'Math', 'Fractions worksheet', { status: 'Graded', submittedAt: '2026-12-22T10:00:00Z', score: 8, maxMarks: 10, feedback: 'Good work' }),
        homeworkOf('0190f3a0-0000-7000-8000-000000000012', 'Math', 'Decimals worksheet', { status: 'Overdue' }),
        homeworkOf('0190f3a0-0000-7000-8000-000000000013', 'Math', 'Ratios worksheet', { status: 'Submitted', submittedAt: '2026-12-22T10:00:00Z' }),
        homeworkOf('0190f3a0-0000-7000-8000-000000000014', 'Math', 'Percent worksheet', { status: 'Pending' }),
      ])
    );

    await expectScreenToShow(fixture, 'Fractions worksheet');
    const element = fixture.nativeElement as HTMLElement;
    expect(element.querySelector('.student-homework__badge--graded')?.textContent).toContain('Graded');
    expect(element.querySelector('.student-homework__badge--overdue')?.textContent).toContain('Overdue');
    expect(element.querySelector('.student-homework__badge--submitted')?.textContent).toContain('Submitted');
    expect(element.querySelector('.student-homework__badge--pending')?.textContent).toContain('Pending');
    expect(element.textContent).toContain('8 / 10');
    expect(element.textContent).toContain('Not marked yet');
    expect(element.textContent).not.toContain('Good work');
  });

  it('filters the list to one subject and shows every subject again for All subjects', async () => {
    configureStudentPortalTesting();
    const fixture = TestBed.createComponent(StudentHomeworkPage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/StudentPortal/me/homework').flush(
      jsonBody([
        homeworkOf('0190f3a0-0000-7000-8000-000000000021', 'Math', 'Fractions worksheet'),
        homeworkOf('0190f3a0-0000-7000-8000-000000000022', 'Physics', 'Forces lab report'),
      ])
    );
    await expectScreenToShow(fixture, 'Fractions worksheet');
    const element = fixture.nativeElement as HTMLElement;

    await pickSubject(fixture, 'Physics');
    expect(element.textContent).toContain('Forces lab report');
    expect(element.textContent).not.toContain('Fractions worksheet');

    await pickSubject(fixture, 'All subjects');
    expect(element.textContent).toContain('Fractions worksheet');
    expect(element.textContent).toContain('Forces lab report');
  });

  it('shows the teacher worksheets in the detail view of the homework', async () => {
    configureStudentPortalTesting();
    const fixture = TestBed.createComponent(StudentHomeworkPage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    const assignmentId = '0190f3a0-0000-7000-8000-000000000041';
    http.expectOne('/api/StudentPortal/me/homework').flush(jsonBody([homeworkOf(assignmentId, 'Math', 'Fractions worksheet', { instructions: 'Solve questions 1 to 10.' })]));
    await expectScreenToShow(fixture, 'Fractions worksheet');
    const element = fixture.nativeElement as HTMLElement;

    [...element.querySelectorAll('button')].find((b) => b.textContent?.includes('View details'))?.click();
    fixture.detectChanges();
    http
      .expectOne(`/api/StudentPortal/me/homework/${assignmentId}/worksheets`)
      .flush(jsonBody([{ id: 'w1', fileName: 'Fractions sheet.pdf', contentType: 'application/pdf', sizeBytes: 10 }]));

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.querySelector('.student-homework__detail')?.textContent).toContain('Fractions sheet.pdf');
    });
  });

  it('opens the detail view with the instructions, the grade and the teacher feedback', async () => {
    configureStudentPortalTesting();
    const fixture = TestBed.createComponent(StudentHomeworkPage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/StudentPortal/me/homework').flush(
      jsonBody([
        homeworkOf('0190f3a0-0000-7000-8000-000000000031', 'Math', 'Fractions worksheet', {
          instructions: 'Solve questions 1 to 10.',
          status: 'Graded',
          submittedAt: '2026-12-22T10:00:00Z',
          score: 8,
          maxMarks: 10,
          feedback: 'Good work',
        }),
      ])
    );
    await expectScreenToShow(fixture, 'Fractions worksheet');
    const element = fixture.nativeElement as HTMLElement;
    expect(element.querySelector('.student-homework__detail')).toBeNull();

    const details = [...element.querySelectorAll('button')].find((b) => b.textContent?.includes('View details')) as HTMLButtonElement;
    details.click();
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    const detail = element.querySelector('.student-homework__detail') as HTMLElement;
    expect(detail.textContent).toContain('Solve questions 1 to 10.');
    expect(detail.textContent).toContain('8 / 10');
    expect(detail.textContent).toContain('Good work');
  });
});

/** Opens the subject filter and picks one option, as the student does. */
async function pickSubject(fixture: ComponentFixture<StudentHomeworkPage>, label: string): Promise<void> {
  const select = (fixture.nativeElement as HTMLElement).querySelector('mat-select') as HTMLElement;
  select.click();
  fixture.detectChanges();
  await fixture.whenStable();
  const option = [...document.querySelectorAll<HTMLElement>('mat-option')].find((o) => o.textContent?.trim() === label);
  expect(option).toBeDefined();
  option?.click();
  fixture.detectChanges();
  await fixture.whenStable();
  fixture.detectChanges();
}

/** A digital homework as the server lists it, not yet handed in. */
/** Opens the page with one digital-upload assignment shown, and returns its id. */
async function openDigitalHomework() {
  configureStudentPortalTesting();
  const fixture = TestBed.createComponent(StudentHomeworkPage);
  const http = TestBed.inject(HttpTestingController);
  fixture.detectChanges();
  const assignmentId = '0190f3a0-0000-7000-8000-000000000003';
  http.expectOne('/api/StudentPortal/me/homework').flush(jsonBody([digitalHomework(assignmentId)]));
  await expectScreenToShow(fixture, 'Fractions worksheet');
  return { fixture, http, assignmentId };
}

const WORD_TYPE = 'application/vnd.openxmlformats-officedocument.wordprocessingml.document';

/** The bytes of a zip archive with one entry: the zip signature, then the entry name, which is how a zip stores it. */
function zipWithEntry(entryName: string): ArrayBuffer {
  return new Uint8Array([0x50, 0x4b, 0x03, 0x04, ...new TextEncoder().encode(entryName)]).buffer;
}

function digitalHomework(id: string) {
  return {
    id,
    courseId: '0190f3a0-0000-7000-8000-000000000004',
    courseName: 'Math',
    campusId: '0190f3a0-0000-7000-8000-000000000005',
    title: 'Fractions worksheet',
    instructions: null,
    publishedAt: '2026-12-21T09:00:00Z',
    dueAt: '2099-12-24T09:00:00Z',
    submissionMode: 'DigitalUpload',
    submittedAt: null,
    status: 'Pending',
    score: null,
    maxMarks: null,
    feedback: null,
  };
}

/** A homework of one course, as the server sends it to the student, with the given fields changed. */
function homeworkOf(id: string, courseName: string, title: string, changes: Record<string, unknown> = {}) {
  return { ...digitalHomework(id), courseName, title, ...changes };
}

function markAsHandedIn(fixture: ComponentFixture<StudentHomeworkPage>): HTMLButtonElement {
  return [...(fixture.nativeElement as HTMLElement).querySelectorAll('button')].find((b) => b.textContent?.includes('Mark as handed in')) as HTMLButtonElement;
}

/** Picks a file in the homework file input, as the browser does when the student chooses one. */
async function chooseFile(fixture: ComponentFixture<StudentHomeworkPage>, file: File): Promise<void> {
  const input = (fixture.nativeElement as HTMLElement).querySelector('input[type="file"]') as HTMLInputElement;
  Object.defineProperty(input, 'files', { value: [file], configurable: true });
  input.dispatchEvent(new Event('change'));
  await fixture.whenStable();
  fixture.detectChanges();
}
