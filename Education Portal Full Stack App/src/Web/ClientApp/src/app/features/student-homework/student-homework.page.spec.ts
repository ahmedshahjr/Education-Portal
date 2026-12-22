import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL } from '../../web-api-client';
import { StudentHomeworkPage } from './student-homework.page';

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

function configure() {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
  });
}

describe('StudentHomeworkPage', () => {
  it('shows each assignment with its course and how it is submitted', async () => {
    configure();
    const fixture = TestBed.createComponent(StudentHomeworkPage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/StudentPortal/me/homework').flush(
      blob([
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

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(element.textContent).toContain('Fractions worksheet');
    });
    expect(element.textContent).toContain('Math');
    expect(element.textContent).toContain('Upload online');
  });

  it('shows the empty state when no homework is published', async () => {
    configure();
    const fixture = TestBed.createComponent(StudentHomeworkPage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/StudentPortal/me/homework').flush(blob([]));

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(element.textContent).toContain('No homework yet');
    });
  });

  it('shows the load error with a retry', async () => {
    configure();
    const fixture = TestBed.createComponent(StudentHomeworkPage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/StudentPortal/me/homework').flush(blob({ title: 'Forbidden', status: 403 }), { status: 403, statusText: 'Forbidden' });

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(element.textContent).toContain('Your homework could not be loaded');
    });
  });
});
