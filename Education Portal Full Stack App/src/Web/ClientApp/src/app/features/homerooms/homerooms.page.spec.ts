import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL } from '../../web-api-client';
import { HomeroomsPage } from './homerooms.page';

/** A JSON response body, as a Blob (the generated client reads response bodies as Blobs). */
const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const CAMPUS = '0190f3a0-0000-7000-8000-000000000021';
const OFFERING = '0190f3a0-0000-7000-8000-000000000022';
const TEACHER = '0190f3a0-0000-7000-8000-000000000023';

function render() {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
  });
  const fixture = TestBed.createComponent(HomeroomsPage);
  const http = TestBed.inject(HttpTestingController);
  fixture.detectChanges();
  return { fixture, http, element: fixture.nativeElement as HTMLElement };
}

/** Answers the three lists the page loads: campuses, class offerings and teachers. */
function answerLists(http: HttpTestingController) {
  http.expectOne((r) => r.url.endsWith('/api/Campuses')).flush(blob([{ id: CAMPUS, name: 'Main Campus', code: 'MC', displayCode: 'MC' }]));
  http
    .expectOne((r) => r.url.includes('/api/ClassOfferings'))
    .flush(blob([{ id: OFFERING, level: 'Class1', academicYear: '2026-27', campusId: CAMPUS }]));
  http
    .expectOne((r) => r.url.includes('/api/UserDetails'))
    .flush(blob([{ id: TEACHER, firstName: 'Sara', lastName: 'Ali', userType: 'Teacher' }]));
}

describe('HomeroomsPage', () => {
  it('loads the campuses, classes and teachers to choose from', async () => {
    const { http, fixture } = render();

    answerLists(http);
    const page = fixture.componentInstance as unknown as {
      campuses: () => { name: string }[];
      offerings: () => { academicYear: string }[];
      teachers: () => { firstName: string }[];
    };
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(page.campuses().map((c) => c.name)).toEqual(['Main Campus']);
    });
    expect(page.offerings().map((o) => o.academicYear)).toEqual(['2026-27']);
    expect(page.teachers().map((t) => t.firstName)).toEqual(['Sara']);
  });

  it('sends the assignment when the form is complete, and does not send a section longer than the server allows', async () => {
    const { http, fixture } = render();
    answerLists(http);
    await vi.waitFor(() => fixture.detectChanges());

    const page = fixture.componentInstance as unknown as {
      form: { setValue: (v: Record<string, string>) => void; controls: { section: { setValue: (v: string) => void; value: string } } };
      assign: () => void;
    };

    // Too long: the form mirrors the server limit, so nothing is sent.
    page.form.setValue({ campusId: CAMPUS, classOfferingId: OFFERING, section: 'ABCDEFGHIJK', teacherId: TEACHER });
    page.assign();
    http.expectNone((r) => r.url.endsWith('/api/Homerooms'));

    // Valid: the assignment is sent once.
    page.form.setValue({ campusId: CAMPUS, classOfferingId: OFFERING, section: 'A', teacherId: TEACHER });
    page.assign();
    const request = http.expectOne((r) => r.url.endsWith('/api/Homerooms') && r.method === 'POST');
    const body = JSON.parse(request.request.body as string) as Record<string, string>;
    expect(body).toEqual(expect.objectContaining({ campusId: CAMPUS, classOfferingId: OFFERING, section: 'A', teacherId: TEACHER }));
    request.flush(blob(TEACHER));
    // The reply is read asynchronously; the form clears only when it has been handled, before the test ends.
    await vi.waitFor(() => expect(page.form.controls.section.value).toBe(''));
  });
});
