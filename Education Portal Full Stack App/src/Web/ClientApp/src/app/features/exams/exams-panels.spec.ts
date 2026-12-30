import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { FormGroup } from '@angular/forms';
import { MatDialog } from '@angular/material/dialog';
import { By } from '@angular/platform-browser';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { describe, expect, it, vi } from 'vitest';
import { openedDialog, provideRights } from '../../shared/testing/form-test-helpers';
import { AccessRight, API_BASE_URL } from '../../web-api-client';
import { AssessmentsPanelComponent } from './assessments-panel.component';
import { ExamsPage } from './exams.page';
import { GradingScalesPanelComponent } from './grading-scales-panel.component';
import { ReportCardPanelComponent } from './report-card-panel.component';

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const COURSE = '0190f3a0-0000-7000-8000-000000000001';
const STUDENT = '0190f3a0-0000-7000-8000-000000000002';
const ASSESSMENT = '0190f3a0-0000-7000-8000-000000000003';
const OFFERING = '0190f3a0-0000-7000-8000-000000000004';
const SCALE = '0190f3a0-0000-7000-8000-000000000005';

function configure(rights: readonly AccessRight[] = Object.values(AccessRight)) {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }, provideRouter([]), provideRights(...rights)],
  });
}

async function settled(fixture: { componentInstance: unknown }): Promise<void> {
  await vi.waitFor(() => expect((fixture.componentInstance as { busy(): boolean }).busy()).toBe(false));
}

describe('GradingScalesPanelComponent', () => {
  async function render(rights?: readonly AccessRight[]) {
    configure(rights);
    const fixture = TestBed.createComponent(GradingScalesPanelComponent);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/GradingScales').flush(
      blob([{ id: SCALE, name: 'Standard', bands: [{ minPercent: 0, maxPercent: 49.99, letter: 'F', points: 0 }, { minPercent: 50, maxPercent: 100, letter: 'A', points: 4 }] }])
    );
    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(element.textContent).toContain('Standard');
    });
    return { fixture, http, element };
  }

  it('shows the bands of a scale from the highest percent down', async () => {
    const { element } = await render();

    expect(element.textContent).toContain('A 50-100 (4)  F 0-49.99 (0)');
  });

  it('offers the page that adds a scale only to a user with the Create right', async () => {
    const { element } = await render();
    expect(element.querySelector('a[href="/exams/grading-scales/new"]')!.textContent).toContain('Add grading scale');
    TestBed.resetTestingModule();

    const viewer = await render([AccessRight.View]);
    expect(viewer.element.querySelector('a[href="/exams/grading-scales/new"]')).toBeNull();
  });
});

describe('AssessmentsPanelComponent', () => {
  async function render(rights?: readonly AccessRight[]) {
    configure(rights);
    const fixture = TestBed.createComponent(AssessmentsPanelComponent);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne((r) => r.url.startsWith('/api/Courses')).flush(blob([{ id: COURSE, name: 'Math', classOfferingId: OFFERING, teacherId: 't' }]));
    http.expectOne((r) => r.url.startsWith('/api/UserDetails')).flush(blob([{ id: STUDENT, firstName: 'Omar', lastName: 'Khan', userType: 'Student' }]));
    await fixture.whenStable();
    fixture.detectChanges();
    return { fixture, http, element: fixture.nativeElement as HTMLElement };
  }

  async function chooseCourse(fixture: { componentInstance: unknown; detectChanges(): void; whenStable(): Promise<unknown> }, http: HttpTestingController) {
    (fixture.componentInstance as { chooseCourse(id: string): void }).chooseCourse(COURSE);
    const request = http.expectOne((r) => r.url.startsWith('/api/Assessments') && r.method === 'GET');
    expect(request.request.urlWithParams).toContain(`courseId=${COURSE}`);
    request.flush(blob([{ id: ASSESSMENT, name: 'Midterm', weight: 40, maximumScore: 50 }]));
    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect((fixture as unknown as { nativeElement: HTMLElement }).nativeElement.textContent).toContain('Midterm');
    });
  }

  it('lists the assessments of the chosen course', async () => {
    const { fixture, http, element } = await render();

    await chooseCourse(fixture, http);

    expect(element.textContent).toContain('40%');
  });

  const button = (element: HTMLElement, text: string) => [...element.querySelectorAll('button')].find((b) => b.textContent?.includes(text));
  const openForm = () => (TestBed.inject(MatDialog).openDialogs[0].componentInstance as { form: FormGroup }).form;

  it('adds an assessment from the dialog and reads the assessments again', async () => {
    const { fixture, http, element } = await render();
    await chooseCourse(fixture, http);
    button(element, 'Add assessment')!.click();
    const dialog = await openedDialog('app-assessment-form-dialog');
    openForm().setValue({ name: 'Final', weight: 60, maximumScore: 100 });

    dialog.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();

    const request = http.expectOne((r) => r.url === '/api/Assessments' && r.method === 'POST');
    expect(JSON.parse(request.request.body as string)).toEqual({ courseId: COURSE, name: 'Final', weight: 60, maximumScore: 100 });
    request.flush(blob('a2'), { status: 200, statusText: 'OK' });
    await vi.waitFor(() => http.expectOne((r) => r.url.startsWith('/api/Assessments') && r.method === 'GET').flush(blob([])));
  });

  it('records a score from the dialog, and starts the next one with the same assessment', async () => {
    const { fixture, http, element } = await render();
    await chooseCourse(fixture, http);
    button(element, 'Record a score')!.click();
    const dialog = await openedDialog('app-score-form-dialog');
    openForm().setValue({ assessmentId: ASSESSMENT, studentId: STUDENT, value: 25 });

    dialog.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();

    http.expectOne((r) => r.url.startsWith('/api/Scores') && r.method === 'PUT').flush(null, { status: 204, statusText: 'No Content' });
    await vi.waitFor(() => expect(TestBed.inject(MatDialog).openDialogs).toHaveLength(0));
    button(element, 'Record a score')!.click();
    await openedDialog('app-score-form-dialog');
    expect(openForm().value).toEqual({ assessmentId: ASSESSMENT, studentId: '', value: 0 });
  });

  it('offers a score only when the course has an assessment', async () => {
    const { fixture, http, element } = await render();
    (fixture.componentInstance as unknown as { chooseCourse(id: string): void }).chooseCourse(COURSE);
    http.expectOne((r) => r.url.startsWith('/api/Assessments')).flush(blob([]));
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('No assessments yet');
    });

    expect(button(element, 'Add assessment')).toBeDefined();
    expect(button(element, 'Record a score')).toBeUndefined();
  });

  it('shows Add with the Create right and Record a score with the Edit right only', async () => {
    const teacher = await render([AccessRight.View, AccessRight.Edit]);
    await chooseCourse(teacher.fixture, teacher.http);
    expect(button(teacher.element, 'Add assessment')).toBeUndefined();
    expect(button(teacher.element, 'Record a score')).toBeDefined();
    TestBed.resetTestingModule();

    const viewer = await render([AccessRight.View]);
    await chooseCourse(viewer.fixture, viewer.http);
    expect(button(viewer.element, 'Add assessment')).toBeUndefined();
    expect(button(viewer.element, 'Record a score')).toBeUndefined();
  });
});

describe('ExamsPage', () => {
  it.each([
    ['the assessments', {}, 'app-assessments-panel'],
    ['the grading scales, after one was added', { tab: 'scales' }, 'app-grading-scales-panel'],
  ])('opens on %s', async (_, query, panel) => {
    configure();
    TestBed.overrideProvider(ActivatedRoute, { useValue: { snapshot: { queryParamMap: convertToParamMap(query) } } });
    const fixture = TestBed.createComponent(ExamsPage);

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(fixture.debugElement.query(By.css(panel))).not.toBeNull();
    });
  });
});

describe('ReportCardPanelComponent', () => {
  it('shows the lines and the grade point average', async () => {
    configure();
    const fixture = TestBed.createComponent(ReportCardPanelComponent);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne((r) => r.url.startsWith('/api/UserDetails')).flush(blob([{ id: STUDENT, firstName: 'Omar', lastName: 'Khan', userType: 'Student' }]));
    http.expectOne((r) => r.url.startsWith('/api/ClassOfferings')).flush(blob([{ id: OFFERING, level: 'Class1', academicYear: '2026-27' }]));
    http.expectOne('/api/GradingScales').flush(blob([{ id: SCALE, name: 'Standard', bands: [] }]));
    await fixture.whenStable();
    (fixture.componentInstance as unknown as { form: { setValue(v: unknown): void } }).form.setValue({ studentId: STUDENT, classOfferingId: OFFERING, gradingScaleId: SCALE });
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;

    element.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();

    const request = http.expectOne((r) => r.url.startsWith('/api/ReportCards'));
    expect(request.request.url).toContain(STUDENT);
    request.flush(blob({ lines: [{ courseName: 'Math', percent: 75, letter: 'A', points: 4 }, { courseName: 'Art' }], gpa: 4 }));

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(element.textContent).toContain('Math');
    });
    expect(element.textContent).toContain('Grade point average:');
    expect(element.textContent).toContain('Art');
    await settled(fixture);
  });
});
