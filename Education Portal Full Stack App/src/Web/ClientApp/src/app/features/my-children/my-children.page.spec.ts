import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL } from '../../web-api-client';
import { MyChildrenPage } from './my-children.page';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const children = [
  { id: 'c-1', firstName: 'Ali', middleName: null, lastName: 'Khan', userType: 'Student', phone: null },
  { id: 'c-2', firstName: 'Zara', middleName: null, lastName: 'Khan', userType: 'Student', phone: null },
];

const attendanceAli = [
  { courseId: 'k-1', courseName: 'Math', counts: { present: 8, absent: 1, late: 0, excused: 1, halfDay: 0, percentage: 90 } },
];

const homeworkAli = [
  {
    id: 'h-1',
    courseId: 'k-1',
    courseName: 'Math',
    campusId: 'p-1',
    title: 'Fractions worksheet',
    instructions: null,
    publishedAt: '2026-12-21T09:00:00Z',
    dueAt: '2026-12-24T09:00:00Z',
    submissionMode: 'DigitalUpload',
  },
];

/** Requests go out after the previous reply has been read, which is asynchronous, so wait for each one to appear. */
const expectRequest = (http: HttpTestingController, url: string) => vi.waitFor(() => http.expectOne(url));

const setup = () => {
  TestBed.configureTestingModule({
    imports: [MyChildrenPage],
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
  });
  const fixture = TestBed.createComponent(MyChildrenPage);
  return { fixture, http: TestBed.inject(HttpTestingController), element: fixture.nativeElement as HTMLElement };
};

describe('MyChildrenPage', () => {
  it('shows the first linked child attendance and homework', async () => {
    const { fixture, http, element } = setup();
    fixture.detectChanges();
    (await expectRequest(http, '/api/Parents/me/children')).flush(json(children));
    (await expectRequest(http, '/api/Parents/me/children/c-1/attendance')).flush(json(attendanceAli));
    (await expectRequest(http, '/api/Parents/me/children/c-1/homework')).flush(json(homeworkAli));

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      const text = element.textContent ?? '';
      expect(text).toContain('Ali Khan');
      expect(text).toContain('Math');
      expect(text).toContain('Present 8');
      expect(text).toContain('90%');
    });
  });

  it('loads the other child when the parent switches, and shows only that child data', async () => {
    const { fixture, http, element } = setup();
    fixture.detectChanges();
    (await expectRequest(http, '/api/Parents/me/children')).flush(json(children));
    (await expectRequest(http, '/api/Parents/me/children/c-1/attendance')).flush(json(attendanceAli));
    (await expectRequest(http, '/api/Parents/me/children/c-1/homework')).flush(json(homeworkAli));

    fixture.componentInstance['select']('c-2');
    (await expectRequest(http, '/api/Parents/me/children/c-2/attendance')).flush(json([]));
    (await expectRequest(http, '/api/Parents/me/children/c-2/homework')).flush(json([]));

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      const text = element.textContent ?? '';
      expect(text).toContain('No attendance recorded yet');
      expect(text).not.toContain('Fractions worksheet');
    });
  });

  it('ignores a late reply for the child the parent has already left', async () => {
    const { fixture, http, element } = setup();
    fixture.detectChanges();
    (await expectRequest(http, '/api/Parents/me/children')).flush(json(children));
    (await expectRequest(http, '/api/Parents/me/children/c-1/attendance')).flush(json(attendanceAli));
    const aliHomework = await expectRequest(http, '/api/Parents/me/children/c-1/homework');

    fixture.componentInstance['select']('c-2');
    (await expectRequest(http, '/api/Parents/me/children/c-2/attendance')).flush(json([]));
    (await expectRequest(http, '/api/Parents/me/children/c-2/homework')).flush(json([]));
    aliHomework.flush(json(homeworkAli));

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(element.textContent ?? '').not.toContain('Fractions worksheet');
    });
  });

  it('shows the empty state when no child is linked', async () => {
    const { fixture, http, element } = setup();
    fixture.detectChanges();
    (await expectRequest(http, '/api/Parents/me/children')).flush(json([]));

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(element.textContent ?? '').toContain('No students linked yet');
    });
  });
});
