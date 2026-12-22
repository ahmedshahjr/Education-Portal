import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL, AssignmentSubmissionMode } from '../../web-api-client';
import { HomeworkAssignmentsPage } from './homework-assignments.page';

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const COURSE = '0190f3a0-0000-7000-8000-000000000001';
const OFFERING = '0190f3a0-0000-7000-8000-000000000002';
const CAMPUS = '0190f3a0-0000-7000-8000-000000000003';

const TOMORROW = new Date(Date.now() + 24 * 60 * 60 * 1000);
/** A value for the datetime-local input, in local time (the form reads it the same way). */
const tomorrowLocal = (() => {
  const pad = (n: number) => String(n).padStart(2, '0');
  return `${TOMORROW.getFullYear()}-${pad(TOMORROW.getMonth() + 1)}-${pad(TOMORROW.getDate())}T09:00`;
})();

interface Host {
  form: { setValue(value: unknown): void; patchValue(value: unknown): void; markAllAsTouched(): void; valid: boolean };
}

async function render() {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
  });
  const fixture = TestBed.createComponent(HomeworkAssignmentsPage);
  const http = TestBed.inject(HttpTestingController);
  fixture.detectChanges();
  http.expectOne((r) => r.url.startsWith('/api/Courses')).flush(blob([{ id: COURSE, name: 'Math', classOfferingId: OFFERING, teacherId: 't' }]));
  http.expectOne((r) => r.url.startsWith('/api/ClassOfferings')).flush(blob([{ id: OFFERING, campusId: CAMPUS, level: 'Class1', academicYear: '2026-27', monthlyFee: 0, currencyCode: 'PKR', seatsTotal: 10, seatsAvailable: 10, status: 'Open', showFee: false }]));
  await settle(fixture, () => {
    const page = fixture.componentInstance as unknown as Host & { lookups: { courses(): unknown[]; offerings(): unknown[] } };
    expect(page.lookups.courses()).toHaveLength(1);
    expect(page.lookups.offerings()).toHaveLength(1);
  });
  return { fixture, http, element: fixture.nativeElement as HTMLElement, host: fixture.componentInstance as unknown as Host };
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

describe('HomeworkAssignmentsPage', () => {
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
    ctx.http.match((r) => r.url.startsWith('/api/Assignments')).forEach((request) => request.flush(blob([])));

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
    ctx.fixture.componentInstance['publish']();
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
    const page = ctx.fixture.componentInstance as unknown as { busy(): boolean };
    await vi.waitFor(() => expect(page.busy()).toBe(false));
    ctx.http.match((r) => r.url.startsWith('/api/Assignments')).forEach((request) => request.flush(blob([])));
  });
});
