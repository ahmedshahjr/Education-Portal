import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { provideRouter } from '@angular/router';
import { describe, expect, it, vi } from 'vitest';
import { ToastService } from '../../shared/services/toast.service';
import { API_BASE_URL } from '../../web-api-client';
import { PROFILE_TABS, ProfileAction, StudentProfilePage } from './student-profile.page';
import { StudentStatusChangeComponent } from './student-status-change.component';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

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

const setup = (action?: ProfileAction) => {
  TestBed.configureTestingModule({
    imports: [StudentProfilePage],
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      provideRouter([]),
      { provide: API_BASE_URL, useValue: '' },
      { provide: ToastService, useValue: { success: vi.fn(), error: vi.fn() } },
    ],
  });
  const fixture = TestBed.createComponent(StudentProfilePage);
  fixture.componentRef.setInput('id', 'stu-1');
  fixture.componentRef.setInput('action', action);
  fixture.detectChanges();
  return { fixture, http: TestBed.inject(HttpTestingController) };
};

describe('StudentProfilePage', () => {
  it('shows the enrolment history oldest first, with the class a promoted student came from', async () => {
    const { fixture, http } = setup();
    fixture.detectChanges();
    const promoted = {
      ...profile,
      enrolments: [
        { classOfferingId: 'co-2', campusId: 'campus-1', level: 'Class2', academicYear: '2026-27', status: 'Active', previousLevel: 'Class1', previousAcademicYear: '2025-26' },
        { classOfferingId: 'co-1', campusId: 'campus-1', level: 'Class1', academicYear: '2025-26', status: 'Completed', previousLevel: undefined, previousAcademicYear: undefined },
      ],
    };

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
    const withDocuments = {
      ...profile,
      documents: [
        { name: 'Birth certificate', isCritical: true, receivedAt: '2026-12-20T09:00:00Z' },
        { name: 'Transfer certificate', isCritical: false, receivedAt: null },
      ],
    };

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

  it('shows the overview of the student in the URL, then the enrolments', async () => {
    const { fixture, http } = setup();
    fixture.detectChanges();

    http.expectOne('/api/Students/stu-1').flush(json(profile));

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(fixture.nativeElement.textContent).toContain('Imran Khan');
    });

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
      const page = fixture.debugElement.query(By.directive(StudentStatusChangeComponent)).componentInstance as unknown as Record<string, any>;
      return { fixture, http, page };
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

      // On success the clearance is read again and the page reloads the profile.
      await vi.waitFor(() => http.expectOne('/api/Students/stu-1').flush(json(profile)));
      answerLeaving(http);
      http.verify();
    });
  });

  it('shows the household, the guardians with their flags and the status history', async () => {
    const { fixture, http } = setup();
    fixture.detectChanges();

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

  it('opens the status tab with Withdraw chosen when the directory asked for it', async () => {
    const { fixture, http } = setup('withdraw');
    http.expectOne('/api/Students/stu-1').flush(json({ ...profile, status: 'Active' }));

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(fixture.debugElement.query(By.directive(StudentStatusChangeComponent))).not.toBeNull();
    });
    const change = fixture.debugElement.query(By.directive(StudentStatusChangeComponent)).componentInstance as unknown as Record<string, any>;
    expect(fixture.componentInstance['tab']()).toBe(PROFILE_TABS.status);
    expect(change['statusForm'].controls.status.value).toBe('Withdrawn');
    answerLeaving(http);
    http.verify();
  });

  it('links back to the list and says why a student the server refuses is not shown', async () => {
    const { fixture, http } = setup();
    http.expectOne('/api/Students/stu-1').flush(new Blob([JSON.stringify({ title: 'This student is on another campus.' })]), { status: 403, statusText: 'Forbidden' });

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(fixture.nativeElement.querySelector('[role="alert"]')?.textContent).toContain('do not have permission');
    });
    expect(fixture.nativeElement.querySelector('a[href="/students"]')).not.toBeNull();
    answerLeaving(http);
    http.verify();
  });
});
