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
          dueAt: '2026-12-24T09:00:00Z',
          submissionMode: 'DigitalUpload',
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

  it('refuses a file that is not a PDF, Word, PNG, JPEG or WebP before sending anything', async () => {
    const { fixture, http } = await openDigitalHomework();

    await chooseFile(fixture, new File(['MZ fake program'], 'virus.exe', { type: 'application/octet-stream' }));

    await expectScreenToShow(fixture, 'Upload a PDF, Word (.docx), PNG, JPEG or WebP file.');
    expect(http.match((request) => request.method === 'POST')).toEqual([]);
  });

  it('refuses a zip archive that is not a Word document before sending anything', async () => {
    const { fixture, http } = await openDigitalHomework();

    await chooseFile(fixture, new File([zipWithEntry('notes.txt')], 'archive.docx', { type: WORD_TYPE }));

    await expectScreenToShow(fixture, 'Upload a PDF, Word (.docx), PNG, JPEG or WebP file.');
    expect(http.match((request) => request.method === 'POST')).toEqual([]);
  });

  it('uploads a Word document as a form to the assignment', async () => {
    const { fixture, http, assignmentId } = await openDigitalHomework();

    await chooseFile(fixture, new File([zipWithEntry('word/document.xml')], 'essay.docx', { type: WORD_TYPE }));

    const upload = http.expectOne(`/api/StudentPortal/me/homework/${assignmentId}/file`);
    expect(upload.request.method).toBe('POST');
    upload.flush(null);
    http.match(`/api/StudentPortal/me/homework/${assignmentId}/files`).forEach((request) => request.flush(jsonBody([])));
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
});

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
    dueAt: '2026-12-24T09:00:00Z',
    submissionMode: 'DigitalUpload',
    submittedAt: null,
  };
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
