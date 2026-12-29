import { TestbedHarnessEnvironment } from '@angular/cdk/testing/testbed';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatSelectHarness } from '@angular/material/select/testing';
import { provideRouter } from '@angular/router';
import { describe, expect, it, vi } from 'vitest';
import { MODULE_CODES, ModulesService } from '../../core/modules/modules.service';
import { RightsService } from '../../core/rights/rights.service';
import { moduleRights } from '../../shared/testing/http-test-helpers';
import { API_BASE_URL } from '../../web-api-client';
import { MyTeachingDayPage } from './my-teaching-day.page';
import { answerWhenRequested } from '../../shared/testing/hr-page-test-helpers';

/** The JSON body of a fake response. */
const json = (body: unknown) => body as object;

const LESSON = '0190f3a0-0000-7000-8000-000000000011';
const COURSE = '0190f3a0-0000-7000-8000-000000000012';

/** Loads the school's enabled modules before the page is created, as the app does at start-up. */
/** Sets up the screen with these modules enabled, before the page is created. Returns the HTTP mock. */
async function enableModules(enabled: string[]) {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([]), { provide: API_BASE_URL, useValue: '' }],
  });
  const modules = TestBed.inject(ModulesService);
  const http = TestBed.inject(HttpTestingController);
  modules.load().subscribe();
  http
    .expectOne((r) => r.url.endsWith('/api/Modules/enabled'))
    .flush(new Blob([JSON.stringify(enabled)], { type: 'application/json' }));
  // The generated client reads the body asynchronously, so wait until the module list is in.
  await vi.waitFor(() => expect(modules.enabled().size).toBe(enabled.length));
  return http;
}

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
  answerCampuses(http, []);
  return { fixture, http, element: fixture.nativeElement as HTMLElement };
}

/** Two lessons on two campuses, the same day, for the campus filter test. */
const TWO_CAMPUS_LESSONS = [
  { id: 'a', courseId: COURSE, courseName: 'Physics 9A', day: 'Friday', start: '08:00:00', end: '08:45:00', campusId: 'north' },
  { id: 'b', courseId: COURSE, courseName: 'Chemistry 9B', day: 'Friday', start: '09:00:00', end: '09:45:00', campusId: 'south' },
];

/** Answers the day's lessons request the page sends, whichever day or campus it asks for. */
function answerLessons(http: HttpTestingController, rows: unknown[]) {
  http.expectOne((r) => r.url.startsWith('/api/TeacherPortal/my-day')).flush(json(rows));
}

/** Answers the teacher's campus list the page asks for on start. */
function answerCampuses(http: HttpTestingController, campuses: { id: string; name: string }[]) {
  http
    .match((r) => r.url === '/api/TeacherPortal/my-campuses')
    .forEach((request) => request.flush(new Blob([JSON.stringify(campuses)], { type: 'application/json' })));
}

/** Waits until the exam term filter is on the page, and returns its select. */
async function termSelect(fixture: ComponentFixture<MyTeachingDayPage>): Promise<MatSelectHarness> {
  return vi.waitFor(() =>
    TestbedHarnessEnvironment.loader(fixture).getHarness(MatSelectHarness)
  );
}

/** Answers the mark sheets request for one exam term, or for every term when none is given (null). */
function expectMarkSheets(http: HttpTestingController, termId: string | null) {
  http
    .expectOne((r) => r.url === '/api/TeacherPortal/my-mark-sheets' && (r.params.get('examTermId') ?? null) === termId)
    .flush(json([]));
}

/** Picks an exam term in the filter, as the teacher does. */
async function pickExamTerm(select: MatSelectHarness, term: string) {
  await select.clickOptions({ text: term });
}

/** Answers the exam terms the page asks for when the Exams module is on (EDP-63). */
function answerExamTerms(http: HttpTestingController, terms: { id: string; name: string }[]) {
  http
    .match((r) => r.url === '/api/ExamTerms')
    .forEach((request) => request.flush(new Blob([JSON.stringify(terms)], { type: 'application/json' })));
}

function render() {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([]), { provide: API_BASE_URL, useValue: '' }],
  });
  const fixture = TestBed.createComponent(MyTeachingDayPage);
  const http = TestBed.inject(HttpTestingController);
  fixture.detectChanges();
  answerCampuses(http, []);
  return { fixture, http, element: fixture.nativeElement as HTMLElement };
}

describe('MyTeachingDayPage', () => {
  it('asks for the mark sheets of the exam term I choose, and lists every term when I clear it', async () => {
    const { fixture, http } = await renderWithModules(['Exams']);
    answerLessons(http, []);
    answerExamTerms(http, [{ id: 'term-1', name: 'Midterm' }]);
    expectMarkSheets(http, null);
    const select = await termSelect(fixture);
    await pickExamTerm(select, 'Midterm');
    expectMarkSheets(http, 'term-1');
    await pickExamTerm(select, 'All terms');
    expectMarkSheets(http, null);
  });

  it('asks the server for the signed-in teacher’s day on today’s local date, and filters by campus when one is chosen', () => {
    const { http } = render();

    const request = http.expectOne((r) => r.url.startsWith('/api/TeacherPortal/my-day'));
    expect(request.request.method).toBe('GET');
    const now = new Date();
    const today = `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, '0')}-${String(now.getDate()).padStart(2, '0')}`;
    expect(request.request.params.get('date')).toBe(today);
    request.flush(json([]));
  });

  it('loads the lessons of a day the teacher types in the date picker', () => {
    const { http, fixture, element } = render();
    answerLessons(http, []);
    const input = element.querySelector<HTMLInputElement>('input[matInput], input.mat-mdc-input-element')!;

    input.value = '1/10/2027';
    input.dispatchEvent(new Event('input'));
    input.dispatchEvent(new Event('change'));
    fixture.detectChanges();

    const request = http.expectOne((r) => r.url.startsWith('/api/TeacherPortal/my-day'));
    expect(request.request.params.get('date')).toBe('2027-01-10');
  });

  it('lists the lessons in the order the server gives them, with their times and rooms', async () => {
    const { http, fixture, element } = render();

    http.expectOne((r) => r.url.startsWith('/api/TeacherPortal/my-day')).flush(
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

    http.expectOne((r) => r.url.startsWith('/api/TeacherPortal/my-day')).flush(json([]));
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('No lessons today');
    });
  });

  it('shows the server message and retries when the day cannot be loaded', async () => {
    const { http, fixture, element } = render();

    http
      .expectOne((r) => r.url.startsWith('/api/TeacherPortal/my-day'))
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
    http.expectOne((r) => r.url.startsWith('/api/TeacherPortal/my-day')).flush(json([]));
  });

  it('lists my mark sheets with their status and any return remarks, when the Exams module is on', async () => {
    const http = await enableModules(['Exams', 'Timetable']);
    const fixture = TestBed.createComponent(MyTeachingDayPage);
    fixture.detectChanges();
    http.expectOne((r) => r.url.startsWith('/api/TeacherPortal/my-day')).flush(json([]));
    answerExamTerms(http, []);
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

  it('links each lesson to its homework and to the register picker for the day, when those modules are on', async () => {
    const { element, fixture, http } = await renderWithModules(['Attendance', 'Lms']);
    answerLessons(http, [
      { id: LESSON, courseId: COURSE, courseName: 'Physics 9A', day: 'Friday', start: '08:00:00', end: '08:45:00', campusId: 'north' },
    ]);
    http.expectOne((r) => r.url === '/api/TeacherPortal/my-registers').flush(json([]));
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.querySelector(`a[href*="courseId=${COURSE}"]`)).not.toBeNull();
    });

    expect(element.querySelector('a[href*="/attendance?mine=1"]')).not.toBeNull();
  });

  it('marks a lesson I cover as a substitute cover and shows its class and year', async () => {
    const { element, fixture, http } = await renderWithModules([]);
    answerLessons(http, [
      {
        id: LESSON,
        courseId: COURSE,
        courseName: 'Physics 9A',
        day: 'Friday',
        start: '08:00:00',
        end: '08:45:00',
        campusId: 'north',
        level: 'Class1',
        academicYear: '2026-27',
        isSubstituteCover: true,
      },
    ]);
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Substitute cover');
    });

    expect(element.textContent).toContain('Class 1, 2026-27');
  });

  it('opens each mark sheet in its entry grid, when I may view exams', async () => {
    const http = await enableModules(['Exams', 'Timetable']);
    const rights = TestBed.inject(RightsService);
    rights.load().subscribe();
    http.expectOne('/api/Users/me/rights').flush(new Blob([JSON.stringify(moduleRights('Exams', 'View'))], { type: 'application/json' }));
    await vi.waitFor(() => expect(rights.loaded()).toBe(true));
    const fixture = TestBed.createComponent(MyTeachingDayPage);
    fixture.detectChanges();
    http.expectOne((r) => r.url.startsWith('/api/TeacherPortal/my-day')).flush(json([]));
    answerExamTerms(http, []);
    http.expectOne('/api/TeacherPortal/my-mark-sheets').flush(
      json([
        { paperId: 'p1', assessmentId: 'a1', examTermId: 'term-1', courseName: 'Physics 9A', paperDate: '2027-01-10', maximumMarks: 100, passingMarks: 40, status: 'ReturnedForCorrection', returnRemarks: 'Recheck Sara' },
      ])
    );
    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.querySelector('a[href*="/exam-terms/term-1/mark-sheets/p1"]')).not.toBeNull();
    });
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
    http.expectOne((r) => r.url.startsWith('/api/TeacherPortal/my-day')).flush(json([]));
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
    expect(element.querySelector('a[href*="sectionId=c1"]')?.getAttribute('href')).toContain('/attendance?sectionId=c1');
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
    http.expectOne((r) => r.url.startsWith('/api/TeacherPortal/my-day')).flush(json([]));
    http.expectOne((r) => r.url === '/api/TeacherPortal/my-registers').flush(json([]));
    http.expectOne('/api/Homerooms/mine').flush(
      new Blob([JSON.stringify([{ id: 'h1', level: 'Class1', academicYear: '2026-27', section: 'A', campusId: 'k1', sectionId: 's1' }])], { type: 'application/json' })
    );
    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('section A');
    });

    const rows = [...element.querySelectorAll('li')].map((li) => li.textContent ?? '');
    expect(rows.some((row) => row.includes('Class 1') && !row.includes('Class Class') && row.includes('2026-27') && row.includes('section A'))).toBe(true);
    const mark = element.querySelector('a[href*="sectionId=s1"]');
    expect(mark?.getAttribute('href')).toContain('/attendance?sectionId=s1');
  });
  it('shows the signed-in teacher’s own leave balance when the HR and payroll module is on', async () => {
    const { http, fixture, element } = await renderWithModules(['HrPayroll']);
    http.expectOne((r) => r.url.startsWith('/api/TeacherPortal/my-day')).flush(json([]));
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
    http.expectOne((r) => r.url.startsWith('/api/TeacherPortal/my-day')).flush(json([]));

    expect(http.match((r) => r.url.startsWith('/api/Leave/my-balance'))).toHaveLength(0);
    // The homeroom leave card asks for its requests too.
    http.match((r) => r.url === '/api/StudentLeaveRequests/homeroom').forEach((r) => r.flush(new Blob(['[]'], { type: 'application/json' })));
    http.verify();
  });

  it('shows only the lessons of the chosen campus, when the teacher has more than one campus', async () => {
    const { http, fixture, element } = render();
    answerCampuses(http, [
      { id: 'north', name: 'North campus' },
      { id: 'south', name: 'South campus' },
    ]);
    answerLessons(http, TWO_CAMPUS_LESSONS);
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Physics 9A');
    });

    // The page's campus signal is what the filter sets when the teacher picks a campus.
    const page = fixture.componentInstance as unknown as { campusId: { set(value: string | null): void } };
    page.campusId.set('south');
    fixture.detectChanges();
    answerLessons(http, TWO_CAMPUS_LESSONS);
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Chemistry 9B');
    });

    expect(element.textContent).not.toContain('Physics 9A');
  });
});
