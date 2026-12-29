import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap } from '@angular/router';
import { describe, expect, it, vi } from 'vitest';
import { CampusScopeService } from '../../core/campus/campus-scope.service';
import { RightsService } from '../../core/rights/rights.service';
import { ToastService } from '../../shared/services/toast.service';
import { API_BASE_URL, AccessRight, StudentStatus } from '../../web-api-client';
import { PROFILE_TABS, StudentDirectoryPage } from './student-directory.page';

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

const profile = {
  id: 'stu-1',
  firstName: 'Ali',
  middleName: undefined,
  lastName: 'Khan',
  phone: undefined,
  dateOfBirth: '2019-03-02',
  gender: 'Male',
  fatherName: 'Imran Khan',
  nationality: 'Pakistani',
  address: 'House 4, Street 9',
  city: 'Lahore',
  classApplied: 'Class 1',
  previousSchool: undefined,
  guardianPhone: '+923001234567',
  admissionDate: '2026-12-17',
  enrolments: [{ classOfferingId: 'co-1', campusId: 'campus-1', level: 'Class1', academicYear: '2026-27', status: 'Active', previousLevel: undefined, previousAcademicYear: undefined }],
  householdCode: null,
  guardians: [],
  statusHistory: [],
  documents: [],
};

/** Answers the clearance and certificate requests that opening a student sends, with nothing blocking and no certificate. */
const answerLeaving = (http: HttpTestingController) => {
  http.match((r) => r.url.endsWith('/leaving-clearance')).forEach((r) => r.flush(json({ openLibraryLoans: 0, heldAssets: 0, feesOutstanding: 0, canLeave: true })));
  http.match((r) => r.url.endsWith('/transfer-certificates')).forEach((r) => r.flush(json([])));
  http.match((r) => r.url === '/api/ClassOfferings').forEach((r) => r.flush(json([])));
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
    answerLeaving(http);
    http.verify();
  });

  it('shows the enrolment history oldest first, with the class a promoted student came from', async () => {
    const { fixture, http } = setup();
    fixture.detectChanges();
    http.expectOne((r) => r.url === '/api/Students?campusId=campus-1').flush(json([student]));
    const promoted = {
      ...profile,
      enrolments: [
        { classOfferingId: 'co-2', campusId: 'campus-1', level: 'Class2', academicYear: '2026-27', status: 'Active', previousLevel: 'Class1', previousAcademicYear: '2025-26' },
        { classOfferingId: 'co-1', campusId: 'campus-1', level: 'Class1', academicYear: '2025-26', status: 'Completed', previousLevel: undefined, previousAcademicYear: undefined },
      ],
    };

    fixture.componentInstance['open']({ id: 'stu-1', admissionNumber: '', name: 'Ali Khan', campusName: '', classApplied: 'Class 1', rollNumber: '', admissionDate: '2026-12-17', guardianPhone: '+923001234567', status: StudentStatus.Active, gradeSection: '', guardianName: '' });
    fixture.componentInstance['tab'].set(PROFILE_TABS.enrolments);
    http.expectOne('/api/Students/stu-1').flush(json(promoted));

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      const items = fixture.nativeElement.querySelectorAll('.mm-students__timeline li');
      expect(items.length).toBe(2);
      expect(items[0].textContent).toContain('2025-26');
      expect(items[0].textContent).toContain('Moved on');
      expect(items[1].textContent).toContain('2026-27');
      expect(items[1].textContent).toContain('Continued from Class1 (2025-26)');
    });
    answerLeaving(http);
    http.verify();
  });

  it('lists the admission checklist with the documents that were received and the ones still missing', async () => {
    const { fixture, http } = setup();
    fixture.detectChanges();
    http.expectOne((r) => r.url === '/api/Students?campusId=campus-1').flush(json([student]));
    const withDocuments = {
      ...profile,
      documents: [
        { name: 'Birth certificate', isCritical: true, receivedAt: '2026-12-20T09:00:00Z' },
        { name: 'Transfer certificate', isCritical: false, receivedAt: null },
      ],
    };

    fixture.componentInstance['open']({ id: 'stu-1', admissionNumber: '', name: 'Ali Khan', campusName: '', classApplied: 'Class 1', rollNumber: '', admissionDate: '2026-12-17', guardianPhone: '+923001234567', status: StudentStatus.Active, gradeSection: '', guardianName: '' });
    fixture.componentInstance['tab'].set(PROFILE_TABS.documents);
    http.expectOne('/api/Students/stu-1').flush(json(withDocuments));

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      const text = fixture.nativeElement.textContent;
      expect(text).toContain('Birth certificate');
      expect(text).toContain('Required');
      expect(text).toContain('Received');
      expect(text).toContain('Transfer certificate');
      expect(text).toContain('Optional');
      expect(text).toContain('Missing');
    });
    answerLeaving(http);
    http.verify();
  });

  it('opens a student overview with its enrolments', async () => {
    const { fixture, http } = setup();
    const scrolledTo: Element[] = [];
    Element.prototype.scrollIntoView = function (this: Element) {
      scrolledTo.push(this);
    };
    fixture.detectChanges();
    http.expectOne((r) => r.url === '/api/Students?campusId=campus-1').flush(json([student]));

    fixture.componentInstance['open']({
      id: 'stu-1',
      name: 'Ali Khan',
      classApplied: 'Class 1',
      admissionDate: '2026-12-17',
      guardianPhone: '+923001234567',
      admissionNumber: '',
      campusName: '',
      rollNumber: '',
      status: StudentStatus.Active, gradeSection: '', guardianName: '',
    });
    http.expectOne('/api/Students/stu-1').flush(json(profile));

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(fixture.nativeElement.textContent).toContain('Imran Khan');
    });
    // The panel is below the table, so opening a student brings it into view (EDP-38).
    expect(scrolledTo.map((e) => e.textContent).join()).toContain('Imran Khan');

    fixture.componentInstance['tab'].set(PROFILE_TABS.enrolments);
    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(fixture.nativeElement.textContent).toContain('2026-27');
    });
    answerLeaving(http);
    http.verify();
  });

  describe('status change', () => {
    const openActiveStudent = async () => {
      const { fixture, http } = setup();
      fixture.detectChanges();
      http.expectOne((r) => r.url === '/api/Students?campusId=campus-1').flush(json([student]));
      fixture.componentInstance['open']({
        id: 'stu-1',
        name: 'Ali Khan',
        classApplied: 'Class 1',
        admissionDate: '2026-12-17',
        guardianPhone: '+923001234567',
        admissionNumber: '',
        campusName: '',
        rollNumber: '',
        status: StudentStatus.Active, gradeSection: '', guardianName: '',
      });
      http.expectOne('/api/Students/stu-1').flush(json({ ...profile, status: 'Active' }));
      await vi.waitFor(async () => {
        await fixture.whenStable();
        expect(fixture.componentInstance['profile']()).not.toBeNull();
      });
      fixture.componentInstance['tab'].set(PROFILE_TABS.status);
      await vi.waitFor(async () => {
        fixture.detectChanges();
        await fixture.whenStable();
        expect(fixture.nativeElement.textContent).toContain('New status');
      });
      return { fixture, http, page: fixture.componentInstance as unknown as Record<string, any> };
    };

    it('offers only the moves the server allows from an active student', async () => {
      const { page, http } = await openActiveStudent();

      expect(page['allowedTargets']()).toEqual(['Suspended', 'Withdrawn', 'TransferredOut']);
      expect(page['hasLeft']()).toBe(false);
      answerLeaving(http);
      http.verify();
    });

    it('refuses a blank reason without sending a request', async () => {
      const { page, http } = await openActiveStudent();
      page['statusForm'].patchValue({ reason: '   ', effectiveDate: new Date(2026, 11, 20) });

      page['changeStatus']();

      expect(page['statusForm'].invalid).toBe(true);
      answerLeaving(http);
      http.verify();
    });

    it('refuses an effective date before the admission date without sending a request', async () => {
      const { fixture, page, http } = await openActiveStudent();
      page['statusForm'].patchValue({ reason: 'Moving abroad', effectiveDate: new Date(2026, 11, 1) });

      page['changeStatus']();
      fixture.detectChanges();

      expect(fixture.nativeElement.textContent).toContain('cannot take effect before the admission date');
      answerLeaving(http);
      http.verify();
    });

    it('blocks a withdrawal while the student still owes fees and sends nothing', async () => {
      const { page, http, fixture } = await openActiveStudent();
      http.expectOne('/api/Students/stu-1/leaving-clearance').flush(json({ openLibraryLoans: 0, heldAssets: 0, feesOutstanding: 500, canLeave: false }));
      await vi.waitFor(() => expect(page['clearance']()).not.toBeNull());
      page['statusForm'].patchValue({ status: 'Withdrawn', reason: 'Moving away', effectiveDate: new Date(2026, 11, 20) });
      fixture.detectChanges();

      expect(page['blockedFromLeaving']()).toBe(true);
      page['changeStatus']();
      fixture.detectChanges();

      expect(fixture.nativeElement.textContent).toContain('cannot leave yet');
      expect(http.match((r) => r.method === 'POST')).toHaveLength(0);
      answerLeaving(http);
      http.verify();
    });

    it('sends a valid status change to the status endpoint', async () => {
      const { page, http } = await openActiveStudent();
      page['statusForm'].patchValue({
        status: 'Withdrawn',
        reason: '  Family relocated  ',
        effectiveDate: new Date(2026, 11, 20),
      });

      page['changeStatus']();

      const req = http.expectOne((r) => r.method === 'POST' && r.url === '/api/Students/stu-1/status');
      expect(JSON.parse(req.request.body as string)).toEqual(
        expect.objectContaining({ studentId: 'stu-1', status: 'Withdrawn', reason: 'Family relocated' }),
      );
      req.flush(json({ status: 'Withdrawn', transferCertificateNumber: 'TC-2026-0001' }));

      // On success the page reloads the profile and the list; answer those reloads, then nothing else is pending.
      http
        .match((r) => r.url.startsWith('/api/Students'))
        .forEach((r) => r.flush(json(r.request.url === '/api/Students/stu-1' ? profile : [student])));
      answerLeaving(http);
      http.verify();
    });
  });

  it('shows the household, the guardians with their flags and the status history', async () => {
    const { fixture, http } = setup();
    fixture.detectChanges();
    http.expectOne((r) => r.url === '/api/Students?campusId=campus-1').flush(json([student]));

    fixture.componentInstance['open']({
      id: 'stu-1',
      admissionNumber: '',
      name: 'Ali Khan',
      campusName: '',
      classApplied: 'Class 1',
      rollNumber: '',
      admissionDate: '2026-12-17',
      guardianPhone: '+923001234567',
      status: StudentStatus.Active, gradeSection: '', guardianName: '',
    });
    http.expectOne('/api/Students/stu-1').flush(
      json({
        ...profile,
        householdCode: 'HH-360',
        guardians: [
          {
            guardianId: 'par-1',
            name: 'Hina Khan',
            phone: '+15555550111',
            hasLegalCustody: true,
            canCollectStudent: false,
            receivesAcademicNotices: true,
            receivesFinancialNotices: true,
          },
        ],
        statusHistory: [{ from: 'Active', to: 'Suspended', reason: 'Fee dispute', effectiveDate: '2026-12-20' }],
      }),
    );

    http.match((r) => r.url.endsWith('/leaving-clearance')).forEach((r) => r.flush(json({ openLibraryLoans: 0, heldAssets: 0, feesOutstanding: 0, canLeave: true })));
    http.match((r) => r.url.endsWith('/transfer-certificates')).forEach((r) => r.flush(json([])));

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      const text: string = fixture.nativeElement.textContent;
      expect(text).toContain('HH-360');
    });

    for (const [tab, expected] of [
      [PROFILE_TABS.guardians, 'Hina Khan'],
      [PROFILE_TABS.status, 'Fee dispute'],
    ] as const) {
      fixture.componentInstance['tab'].set(tab);
      await vi.waitFor(async () => {
        await fixture.whenStable();
        fixture.detectChanges();
        expect(fixture.nativeElement.textContent).toContain(expected);
      });
    }
    answerLeaving(http);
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
    answerLeaving(http);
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
    answerLeaving(http);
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
    answerLeaving(http);
    http.verify();
    vi.unstubAllGlobals();
  });
});
