import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap, provideRouter } from '@angular/router';
import { describe, expect, it, vi } from 'vitest';
import { CampusScopeService } from '../../core/campus/campus-scope.service';
import { RightsService } from '../../core/rights/rights.service';
import { ToastService } from '../../shared/services/toast.service';
import { API_BASE_URL, AccessRight } from '../../web-api-client';
import { StudentDirectoryPage } from './student-directory.page';

/** The campus a dashboard drill-down names in the URL; null when none. Set by a test before the page is created. */
let requestedCampus: string | null = null;
const select = vi.fn();

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const student = {
  id: 'stu-1',
  firstName: 'Ali',
  middleName: undefined,
  lastName: 'Khan',
  classApplied: 'Class 1',
  admissionDate: '2026-12-17',
  guardianPhone: '+923001234567',
  level: 'Class1',
};

/** The page loads the school's sections for the section filter at start; the tests here do not use them. */
const answerSections = (http: HttpTestingController) => {
  http.match((r) => r.url === '/api/Sections').forEach((r) => r.flush(json([])));
};

const setup = (campusId = 'campus-1', canExport = false) => {
  TestBed.configureTestingModule({
    imports: [StudentDirectoryPage],
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      provideRouter([]),
      { provide: API_BASE_URL, useValue: '' },
      { provide: RightsService, useValue: { can: (_module: unknown, right: AccessRight) => canExport && right === AccessRight.Export } },
      { provide: ToastService, useValue: { success: vi.fn(), error: vi.fn() } },
      { provide: CampusScopeService, useValue: { selectedId: signal(campusId), select } },
      { provide: ActivatedRoute, useValue: { snapshot: { get queryParamMap() { return convertToParamMap(requestedCampus ? { campusId: requestedCampus } : {}); } } } },
    ],
  });
  const fixture = TestBed.createComponent(StudentDirectoryPage);
  const http = TestBed.inject(HttpTestingController);
  answerSections(http);
  return { fixture, http };
};

describe('StudentDirectoryPage', () => {
  it('lists the students of the selected campus', async () => {
    const { fixture, http } = setup('campus-1');
    fixture.detectChanges();
    http.expectOne((r) => r.url === '/api/Students?campusId=campus-1').flush(json([student]));

    // The generated client reads the response as a blob, so the rows arrive after a few ticks.
    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(fixture.nativeElement.textContent).toContain('Ali Khan');
      expect(fixture.nativeElement.textContent).toContain('Class 1');
    });
    http.verify();
  });

  it('selects the campus that the dashboard drill-down names', () => {
    requestedCampus = 'campus-2';
    select.mockClear();
    try {
      const { fixture, http } = setup('campus-1');
      fixture.detectChanges();
      expect(select).toHaveBeenCalledWith('campus-2');
      http.match(() => true).forEach((r) => r.flush(json([])));
    } finally {
      requestedCampus = null;
    }
  });
  it('sends the filters to the server, so the search also finds admission and roll numbers', async () => {
    const { fixture, http } = setup('campus-1');
    fixture.detectChanges();
    http.expectOne((r) => r.url === '/api/Students?campusId=campus-1').flush(json([student]));

    fixture.componentInstance['filters'].patchValue({ search: 'ADM-0001', status: 'Active' });

    await vi.waitFor(() =>
      http.expectOne((r) => r.url === '/api/Students?search=ADM-0001&campusId=campus-1&status=Active').flush(json([student])),
    );
    http.verify();
  });

  it('sends the grade and the section to the server, so the list and the CSV follow them', async () => {
    const { fixture, http } = setup('campus-1');
    fixture.detectChanges();
    http.expectOne((r) => r.url === '/api/Students?campusId=campus-1').flush(json([student]));

    fixture.componentInstance['filters'].patchValue({ grade: 'Class2', section: 'sec-1' });
    await vi.waitFor(() =>
      http.expectOne((r) => r.url === '/api/Students?campusId=campus-1&grade=Class2&sectionId=sec-1').flush(json([student])),
    );
    http.verify();
  });

  it('shows the export button only to a user with the Export right', () => {
    const exportButton = (canExport: boolean) => {
      const { fixture } = setup('campus-1', canExport);
      fixture.detectChanges();
      const found = fixture.nativeElement.querySelector('.mm-students__export');
      TestBed.resetTestingModule();
      return found;
    };

    expect(exportButton(false)).toBeNull();
    expect(exportButton(true)).not.toBeNull();
  });

  it('shows the grade, section and primary guardian, and offers the actions the user has rights for', async () => {
    const { fixture, http } = setup('campus-1', true);
    fixture.detectChanges();
    http
      .expectOne((r) => r.url === '/api/Students?campusId=campus-1')
      .flush(json([{ ...student, status: 'Active', level: 'Class1', sectionName: 'A', primaryGuardianName: 'Imran Khan' }]));

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(fixture.nativeElement.textContent).toContain('Imran Khan');
    });
    expect(fixture.nativeElement.textContent).toContain('Class 1 · A');
    // The stubbed rights give neither Edit right, so only View is offered.
    const actions = [...fixture.nativeElement.querySelectorAll('td button')].map((b) => (b as HTMLElement).textContent?.trim());
    expect(actions).toEqual(['View']);
  });

  it('downloads the campus directory as CSV with the filters applied', async () => {
    const createObjectUrl = vi.fn(() => 'blob:directory');
    vi.stubGlobal('URL', Object.assign(URL, { createObjectURL: createObjectUrl, revokeObjectURL: vi.fn() }));
    const { fixture, http } = setup('campus-1');
    fixture.detectChanges();
    http.expectOne((r) => r.url === '/api/Students?campusId=campus-1').flush(json([student]));

    fixture.componentInstance['filters'].patchValue({ academicYear: '2026-27' });
    await vi.waitFor(() =>
      http.expectOne((r) => r.url === '/api/Students?campusId=campus-1&academicYear=2026-27').flush(json([student])),
    );

    fixture.componentInstance['exportCsv']();

    await vi.waitFor(() =>
      http
        .expectOne((r) => r.url === '/api/Students/export?campusId=campus-1&academicYear=2026-27')
        .flush(new Blob(['Admission number,First name\n'], { type: 'text/csv' })),
    );
    await vi.waitFor(() => expect(createObjectUrl).toHaveBeenCalledOnce());
    http.verify();
    vi.unstubAllGlobals();
  });

  it('opens the student page from a row, and from View', async () => {
    const { fixture, http } = setup();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    fixture.detectChanges();
    http.expectOne((r) => r.url === '/api/Students?campusId=campus-1').flush(json([{ ...student, status: 'Active' }]));
    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(fixture.nativeElement.textContent).toContain('Ali Khan');
    });

    fixture.nativeElement.querySelector('td button').click();

    expect(navigate).toHaveBeenCalledOnce();
    expect(navigate).toHaveBeenCalledWith(['/students', 'stu-1'], undefined);
    http.verify();
  });
});
