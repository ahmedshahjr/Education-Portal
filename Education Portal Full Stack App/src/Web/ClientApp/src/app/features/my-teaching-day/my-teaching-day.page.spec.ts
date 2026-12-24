import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { describe, expect, it, vi } from 'vitest';
import { MODULE_CODES, ModulesService } from '../../core/modules/modules.service';
import { API_BASE_URL } from '../../web-api-client';
import { MyTeachingDayPage } from './my-teaching-day.page';
import { answerWhenRequested } from '../../shared/testing/hr-page-test-helpers';

/** The JSON body of a fake response. */
const json = (body: unknown) => body as object;

const LESSON = '0190f3a0-0000-7000-8000-000000000011';
const COURSE = '0190f3a0-0000-7000-8000-000000000012';

/** Loads the school's enabled modules before the page is created, as the app does at start-up. */
async function renderWithModules(enabled: string[]) {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([]), { provide: API_BASE_URL, useValue: '' }],
  });
  const http = TestBed.inject(HttpTestingController);
  TestBed.inject(ModulesService).load().subscribe();
  http.expectOne('/api/Modules/enabled').flush(new Blob([JSON.stringify(enabled)], { type: 'application/json' }));
  await vi.waitFor(() => expect(TestBed.inject(ModulesService).enabled().size).toBe(enabled.length));
  const fixture = TestBed.createComponent(MyTeachingDayPage);
  fixture.detectChanges();
  return { fixture, http, element: fixture.nativeElement as HTMLElement };
}

function render() {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([]), { provide: API_BASE_URL, useValue: '' }],
  });
  const fixture = TestBed.createComponent(MyTeachingDayPage);
  const http = TestBed.inject(HttpTestingController);
  fixture.detectChanges();
  return { fixture, http, element: fixture.nativeElement as HTMLElement };
}

describe('MyTeachingDayPage', () => {
  it('asks the server for the signed-in teacher’s day, with no date, so the server uses today', () => {
    const { http } = render();

    const request = http.expectOne((r) => r.url === '/api/TeacherPortal/my-day');
    expect(request.request.method).toBe('GET');
    expect(request.request.params.has('date')).toBe(false);
    request.flush(json([]));
  });

  it('lists the lessons in the order the server gives them, with their times and rooms', async () => {
    const { http, fixture, element } = render();

    http.expectOne('/api/TeacherPortal/my-day').flush(
      json([
        { id: LESSON, courseId: COURSE, courseName: 'Physics 9A', day: 'Friday', start: '08:00:00', end: '08:45:00', room: 'Lab 2' },
        { id: 'second', courseId: COURSE, courseName: 'Physics 10B', day: 'Friday', start: '09:00:00', end: '09:45:00' },
      ])
    );
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Physics 9A');
    });

    const rows = [...element.querySelectorAll('li')].map((li) => li.textContent ?? '');
    expect(rows).toHaveLength(2);
    expect(rows[0]).toContain('08:00 – 08:45');
    expect(rows[0]).toContain('Lab 2');
    expect(rows[1]).toContain('Physics 10B');
    expect(rows[1]).not.toContain('Lab');
  });

  it('shows an empty state when the teacher has no lessons today', async () => {
    const { http, fixture, element } = render();

    http.expectOne('/api/TeacherPortal/my-day').flush(json([]));
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('No lessons today');
    });
  });

  it('shows the server message and retries when the day cannot be loaded', async () => {
    const { http, fixture, element } = render();

    http
      .expectOne('/api/TeacherPortal/my-day')
      .flush(json({ title: 'Module not enabled', detail: 'The Timetable module is off for this school.' }), {
        status: 403,
        statusText: 'Forbidden',
        headers: { 'Content-Type': 'application/problem+json' },
      });
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('could not be loaded');
    });

    const retry = [...element.querySelectorAll('button')].find((b) => b.textContent?.includes('Try again'));
    retry!.click();
    http.expectOne('/api/TeacherPortal/my-day').flush(json([]));
  });

  it('lists my mark sheets with their status and any return remarks, when the Exams module is on', async () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([]), { provide: API_BASE_URL, useValue: '' }],
    });
    const modules = TestBed.inject(ModulesService);
    const http = TestBed.inject(HttpTestingController);
    modules.load().subscribe();
    http
      .expectOne((r) => r.url.endsWith('/api/Modules/enabled'))
      .flush(new Blob([JSON.stringify(['Exams', 'Timetable'])], { type: 'application/json' }));
    // The generated client reads the body asynchronously, so wait until the module list is in.
    await vi.waitFor(() => expect(modules.isEnabled(MODULE_CODES.exams)).toBe(true));
    const fixture = TestBed.createComponent(MyTeachingDayPage);
    fixture.detectChanges();
    http.expectOne('/api/TeacherPortal/my-day').flush(json([]));
    http.expectOne('/api/TeacherPortal/my-mark-sheets').flush(
      json([
        { paperId: 'p1', assessmentId: 'a1', courseName: 'Physics 9A', paperDate: '2027-01-10', maximumMarks: 100, passingMarks: 40, status: 'ReturnedForCorrection', returnRemarks: 'Recheck Sara' },
        { paperId: 'p2', assessmentId: 'a2', courseName: 'Physics 10B', paperDate: '2027-01-11', maximumMarks: 100, passingMarks: 40, status: 'Approved' },
      ])
    );
    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Physics 9A');
    });

    const text = element.textContent ?? '';
    expect(text).toContain('Returned');
    expect(text).toContain('Recheck Sara');
    expect(text).toContain('Approved');
    expect(text).toContain('2027-01-10');
  });

  it('lists each of my courses with its register state today, when the Attendance module is on', async () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([]), { provide: API_BASE_URL, useValue: '' }],
    });
    const modules = TestBed.inject(ModulesService);
    const http = TestBed.inject(HttpTestingController);
    modules.load().subscribe();
    http
      .expectOne((r) => r.url.endsWith('/api/Modules/enabled'))
      .flush(new Blob([JSON.stringify(['Attendance'])], { type: 'application/json' }));
    await vi.waitFor(() => expect(modules.isEnabled(MODULE_CODES.attendance)).toBe(true));
    const fixture = TestBed.createComponent(MyTeachingDayPage);
    fixture.detectChanges();
    http.expectOne('/api/TeacherPortal/my-day').flush(json([]));
    http.expectOne((r) => r.url === '/api/TeacherPortal/my-registers').flush(
      json([
        { sectionId: 'c1', sectionName: 'Art', saved: false, locked: false },
        { sectionId: 'c2', sectionName: 'Math', saved: true, locked: true },
      ])
    );
    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Math');
    });

    const text = element.textContent ?? '';
    expect(text).toContain('Not taken yet');
    expect(text).toContain('Locked');
  });

  it('lists my homeroom sections with their class, year and section, when the Attendance module is on', async () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([]), { provide: API_BASE_URL, useValue: '' }],
    });
    const modules = TestBed.inject(ModulesService);
    const http = TestBed.inject(HttpTestingController);
    modules.load().subscribe();
    http
      .expectOne((r) => r.url.endsWith('/api/Modules/enabled'))
      .flush(new Blob([JSON.stringify(['Attendance'])], { type: 'application/json' }));
    await vi.waitFor(() => expect(modules.isEnabled(MODULE_CODES.attendance)).toBe(true));
    const fixture = TestBed.createComponent(MyTeachingDayPage);
    fixture.detectChanges();
    http.expectOne('/api/TeacherPortal/my-day').flush(json([]));
    http.expectOne((r) => r.url === '/api/TeacherPortal/my-registers').flush(json([]));
    http.expectOne('/api/Homerooms/mine').flush(
      new Blob([JSON.stringify([{ id: 'h1', level: 'Class1', academicYear: '2026-27', section: 'A', campusId: 'k1' }])], { type: 'application/json' })
    );
    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('section A');
    });

    const rows = [...element.querySelectorAll('li')].map((li) => li.textContent ?? '');
    expect(rows.some((row) => row.includes('Class1') && row.includes('2026-27') && row.includes('section A'))).toBe(true);
  });
  it('shows the signed-in teacher’s own leave balance when the HR and payroll module is on', async () => {
    const { http, fixture, element } = await renderWithModules(['HrPayroll']);
    http.expectOne('/api/TeacherPortal/my-day').flush(json([]));
    http.expectOne((r) => r.url.startsWith('/api/Leave/my-balance')).flush(new Blob([JSON.stringify([
      { type: 'Annual', allowance: 20, used: 3, remaining: 17 },
      { type: 'Sick', allowance: null, used: 0, remaining: null },
    ])], { type: 'application/json' }));
    http.expectOne((r) => r.url.startsWith('/api/StaffAttendance/my?')).flush(new Blob(['[]'], { type: 'application/json' }));
    http.expectOne('/api/Leave/my-applications').flush(new Blob(['[]'], { type: 'application/json' }));
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('My leave balance');
      expect(element.textContent).toContain('17');
    });
    // The homeroom leave card asks for its requests too.
    http.match((r) => r.url === '/api/StudentLeaveRequests/homeroom').forEach((r) => r.flush(new Blob(['[]'], { type: 'application/json' })));
    http.verify();
  });

  it('does not ask for the leave balance when the HR and payroll module is off', async () => {
    const { http } = await renderWithModules([]);
    http.expectOne('/api/TeacherPortal/my-day').flush(json([]));

    expect(http.match((r) => r.url.startsWith('/api/Leave/my-balance'))).toHaveLength(0);
    // The homeroom leave card asks for its requests too.
    http.match((r) => r.url === '/api/StudentLeaveRequests/homeroom').forEach((r) => r.flush(new Blob(['[]'], { type: 'application/json' })));
    http.verify();
  });
});
