import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL } from '../../web-api-client';
import { StudentDashboardComponent } from './student-dashboard.component';

/** The generated client reads responses as a Blob, so specs send a JSON body as one. */
function jsonBody(value: unknown): Blob {
  return new Blob([JSON.stringify(value)], { type: 'application/json' });
}

const future = new Date(Date.now() + 3 * 24 * 60 * 60 * 1000).toISOString();
const past = new Date(Date.now() - 3 * 24 * 60 * 60 * 1000).toISOString();

function setUp() {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
  });
  const fixture = TestBed.createComponent(StudentDashboardComponent);
  const http = TestBed.inject(HttpTestingController);
  fixture.detectChanges();
  return { fixture, http, element: fixture.nativeElement as HTMLElement };
}

describe('StudentDashboardComponent', () => {
  it('lists only homework still due, earliest first, with whether it is handed in', async () => {
    const { fixture, http, element } = setUp();
    http.expectOne('/api/StudentPortal/me/homework').flush(jsonBody([
      { id: 'h1', courseId: 'c', courseName: 'Maths 9A', campusId: 'k', title: 'Late sums', dueAt: past, publishedAt: past, submissionMode: 'DigitalUpload' },
      { id: 'h2', courseId: 'c', courseName: 'Physics 9A', campusId: 'k', title: 'Lab report', dueAt: future, publishedAt: past, submissionMode: 'PhysicalNotebook', submittedAt: past },
    ]));
    http.expectOne('/api/StudentPortal/me/attendance').flush(jsonBody([]));
    http.expectOne('/api/StudentPortal/me/results').flush(jsonBody([]));

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Lab report');
    });
    expect(element.textContent).not.toContain('Late sums');
    expect(element.textContent).toContain('Handed in');
  });

  it('shows a dash, not "null%", for a section whose marks are all excused', async () => {
    const { fixture, http, element } = setUp();
    http.expectOne('/api/StudentPortal/me/homework').flush(jsonBody([]));
    http.expectOne('/api/StudentPortal/me/attendance').flush(jsonBody([
      { sectionId: 's2', sectionName: 'Class 9B', counts: { present: 0, absent: 0, late: 0, halfDay: 0, excused: 3, percentage: null } },
    ]));
    http.expectOne('/api/StudentPortal/me/results').flush(jsonBody([]));

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Class 9B');
    });
    expect(element.textContent).not.toContain('null%');
    expect(element.textContent).toContain('—');
  });

  it('hides a card whose module is off for the school instead of failing', async () => {
    const { fixture, http, element } = setUp();
    http.expectOne('/api/StudentPortal/me/homework').flush(jsonBody({ title: 'Forbidden', status: 403 }), { status: 403, statusText: 'Forbidden' });
    http.expectOne('/api/StudentPortal/me/attendance').flush(jsonBody([
      { sectionId: 's1', sectionName: 'Class 9A', counts: { present: 8, absent: 2, late: 0, halfDay: 0, excused: 0, percentage: 80 } },
    ]));
    http.expectOne('/api/StudentPortal/me/results').flush(jsonBody([]));

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Class 9A');
    });
    expect(element.textContent).not.toContain('Upcoming homework');
  });
});
