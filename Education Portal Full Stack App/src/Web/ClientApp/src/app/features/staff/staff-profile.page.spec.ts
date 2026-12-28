import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ActivatedRoute, provideRouter } from '@angular/router';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { RightsService } from '../../core/rights/rights.service';
import { API_BASE_URL } from '../../web-api-client';
import { StaffProfilePage } from './staff-profile.page';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

/** A profile as the server sends it; the new tests change only what they need. */
const profileOf = (id: string, extra: Record<string, unknown>) => ({
  id,
  campusId: 'campus-1',
  campusName: 'North Campus',
  contractType: 'Permanent',
  joiningDate: '2026-08-01',
  ...extra,
});

/** Opens the tab at the given position (0 is the overview) and lets it render. */
const openTab = (fixture: { detectChanges: () => void }, element: HTMLElement, index: number) => {
  element.querySelectorAll<HTMLElement>('[role="tab"]')[index]?.click();
  fixture.detectChanges();
};

/** Opens a profile with an empty salary list, the two requests the page sends first. Records are answered by the caller. */
const openProfileWithRecords = async (id: string, profile: Record<string, unknown>) => {
  const { fixture, http, element } = setup(id);
  fixture.detectChanges();
  http.expectOne((r) => r.url === `/api/StaffProfiles/${id}`).flush(json(profile));
  http.expectOne((r) => r.url === `/api/StaffProfiles/${id}/salary-changes`).flush(json([]));
  return { fixture, http, element };
};

/** Runs change detection until the page has issued a matching request, then answers it. */
const answer = async (fixture: { detectChanges: () => void }, http: HttpTestingController, match: (url: string) => boolean, body: Blob) => {
  await vi.waitFor(() => {
    fixture.detectChanges();
    http.expectOne((r) => match(r.url)).flush(body);
  });
};

const setup = (id: string) => {
  TestBed.configureTestingModule({
    imports: [StaffProfilePage],
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      provideRouter([]),
      { provide: API_BASE_URL, useValue: '' },
      { provide: RightsService, useValue: { can: () => true, canAnywhere: () => true, isParent: () => false } },
      { provide: ActivatedRoute, useValue: { snapshot: { paramMap: new Map([['id', id]]) as never } } },
    ],
  });
  const fixture = TestBed.createComponent(StaffProfilePage);
  return { fixture, http: TestBed.inject(HttpTestingController), element: fixture.nativeElement as HTMLElement };
};

describe('StaffProfilePage', () => {
  it('shows the teaching fields of a teacher and loads the profile by its id', async () => {
    const { fixture, http, element } = setup('staff-1');
    fixture.detectChanges();
    http.expectOne((r) => r.url === '/api/StaffProfiles/staff-1').flush(
      json({
        id: 'staff-1',
        employeeCode: 'EMP-0002-0001',
        firstName: 'Hina',
        lastName: 'Khan',
        campusName: 'North Campus',
        track: 'Teaching',
        contractType: 'Permanent',
        highestQualification: 'MSc Mathematics',
        maxWeeklyPeriods: 24,
        substituteEligible: true,
        joiningDate: '2026-08-01',
      }),
    );

    await vi.waitFor(async () => {
      await fixture.whenStable();
      openTab(fixture, element, 1);
      expect(element.textContent).toContain('MSc Mathematics');
      expect(element.textContent).not.toContain('Designation');
    });
  });

  it('shows the subjects, grade levels and current salary of a teacher', async () => {
    const { fixture, http, element } = setup('staff-1');
    fixture.detectChanges();
    http.expectOne((r) => r.url === '/api/StaffProfiles/staff-1').flush(
      json({
        id: 'staff-1',
        employeeCode: 'EMP-0002-0001',
        firstName: 'Hina',
        lastName: 'Khan',
        campusName: 'North Campus',
        track: 'Teaching',
        contractType: 'Permanent',
        subjectSpecialisations: ['Mathematics', 'Urdu'],
        eligibleGradeLevels: ['Class9', 'Class10'],
        monthlySalary: 85000,
        joiningDate: '2026-08-01',
      }),
    );

    await vi.waitFor(async () => {
      await fixture.whenStable();
      openTab(fixture, element, 1);
      expect(element.textContent).toContain('Mathematics, Urdu');
      expect(element.textContent).toContain('Eligible grade levels');
      openTab(fixture, element, 2);
      expect(element.textContent).toMatch(/Current monthly salary: 85,?000\.00/);
    });
  });

  it('lists the salary changes of the staff member and shows that a pending one is waiting', async () => {
    const { fixture, http, element } = setup('staff-2');
    fixture.detectChanges();
    http.expectOne((r) => r.url === '/api/StaffProfiles/staff-2').flush(
      json({
        id: 'staff-2',
        employeeCode: 'EMP-0002-0002',
        firstName: 'Omar',
        lastName: 'Ali',
        campusName: 'North Campus',
        track: 'NonTeaching',
        contractType: 'Permanent',
        joiningDate: '2026-08-01',
      }),
    );
    http.expectOne((r) => r.url === '/api/StaffProfiles/staff-2/salary-changes').flush(
      json([{ id: 'chg-1', amount: 85000, status: 'Pending', requestedAt: '2026-12-20T10:00:00Z' }]),
    );

    await vi.waitFor(async () => {
      await fixture.whenStable();
      openTab(fixture, element, 2);
      expect(element.textContent).toContain('85000');
      expect(element.textContent).toContain('Pending');
    });
  });

  it('lists only this person’s clearances on the compliance tab', async () => {
    const { fixture, http, element } = await openProfileWithRecords(
      'staff-4',
      profileOf('staff-4', { personId: 'person-4', employeeCode: 'EMP-0002-0004', firstName: 'Ali', lastName: 'Raza', track: 'Teaching' }),
    );
    await answer(fixture, http, (u) => u.startsWith('/api/StaffClearances'), json([
      { id: 'c-1', staffId: 'person-4', staffName: 'Ali Raza', campusId: 'campus-1', type: 'PoliceClearance', status: 'Verified', standing: 'Verified', expiryDate: '2027-06-30' },
      { id: 'c-2', staffId: 'person-9', staffName: 'Other Person', campusId: 'campus-1', type: 'TeachingPermit', status: 'Pending', standing: 'Pending', expiryDate: null },
    ]));
    await answer(fixture, http, (u) => u.startsWith('/api/ExitClearances'), json([]));

    await vi.waitFor(async () => {
      await fixture.whenStable();
      openTab(fixture, element, 3);
      expect(element.textContent).toContain('Police clearance');
      expect(element.textContent).toContain('Verified');
      expect(element.textContent).not.toContain('Teaching permit');
    });
  });

  it('shows the exit of this person with each department’s sign-off', async () => {
    const { fixture, http, element } = await openProfileWithRecords(
      'staff-5',
      profileOf('staff-5', { personId: 'person-5', employeeCode: 'EMP-0002-0005', firstName: 'Zara', lastName: 'Ahmed', track: 'NonTeaching', contractType: 'Contractual' }),
    );
    await answer(fixture, http, (u) => u.startsWith('/api/StaffClearances'), json([]));
    await answer(fixture, http, (u) => u.startsWith('/api/ExitClearances'), json([
      {
        id: 'x-1',
        staffId: 'person-5',
        staffName: 'Zara Ahmed',
        campusId: 'campus-1',
        type: 'Resignation',
        exitDate: '2026-12-31',
        status: 'InProgress',
        library: { cleared: true, clearedAt: '2026-12-20T10:00:00Z', remarks: null },
        inventory: { cleared: false, clearedAt: null, remarks: null },
        loans: { cleared: false, clearedAt: null, remarks: null },
        completedAt: null,
      },
    ]));

    await vi.waitFor(async () => {
      await fixture.whenStable();
      openTab(fixture, element, 4);
      expect(element.textContent).toContain('In progress');
      expect(element.textContent).toContain('Library');
      expect(element.textContent).toContain('Waiting');
    });
  });

  it('refuses an invalid IBAN before any request is sent, and sends a valid one to the server', async () => {
    const { fixture, http, element } = setup('staff-3');
    fixture.detectChanges();
    http.expectOne((r) => r.url === '/api/StaffProfiles/staff-3').flush(
      json({
        id: 'staff-3',
        employeeCode: 'EMP-0002-0003',
        firstName: 'Sara',
        lastName: 'Noor',
        campusName: 'North Campus',
        track: 'Teaching',
        contractType: 'Permanent',
        highestQualification: 'BSc',
        maxWeeklyPeriods: 20,
        substituteEligible: false,
        joiningDate: '2026-08-01',
        regionalStaffIdLast4: '1234',
        ibanLast4: '0000',
      }),
    );
    http.expectOne((r) => r.url === '/api/StaffProfiles/staff-3/salary-changes').flush(json([]));

    await vi.waitFor(async () => {
      await fixture.whenStable();
      openTab(fixture, element, 2);
      expect(element.textContent).toContain('Bank account ending in');
    });

    const control = fixture.componentInstance['ibanControl'];
    control.setValue('DE00 1234');
    control.markAsTouched();
    fixture.detectChanges();
    expect(control.invalid).toBe(true);
    http.expectNone((r) => r.url === '/api/StaffProfiles/staff-3' && r.method === 'PUT');

    control.setValue('GB82 WEST 1234 5698 7654 32');
    fixture.componentInstance['regionalStaffIdControl'].setValue('EMP-77');
    fixture.componentInstance['saveSecureDetails']();
    const request = http.expectOne((r) => r.url === '/api/StaffProfiles/staff-3/secure-details');
    expect(JSON.parse(request.request.body as string)).toEqual({
      id: 'staff-3',
      regionalStaffId: 'EMP-77',
      iban: 'GB82 WEST 1234 5698 7654 32',
    });
    request.flush(null);
  });
  it('sets the monthly allowance: refuses an amount above the limit before any request, then saves it', async () => {
    const { fixture, http, element } = setup('staff-3');
    fixture.detectChanges();
    const profile = {
      id: 'staff-3',
      employeeCode: 'EMP-0002-0003',
      firstName: 'Sara',
      lastName: 'Noor',
      campusName: 'North Campus',
      track: 'Teaching',
      contractType: 'Permanent',
      highestQualification: 'BSc',
      maxWeeklyPeriods: 20,
      substituteEligible: false,
      joiningDate: '2026-08-01',
      monthlyAllowance: 150,
    };
    http.expectOne((r) => r.url === '/api/StaffProfiles/staff-3').flush(json(profile));
    http.expectOne((r) => r.url === '/api/StaffProfiles/staff-3/salary-changes').flush(json([]));

    await vi.waitFor(async () => {
      await fixture.whenStable();
      openTab(fixture, element, 2);
      expect(element.textContent).toContain('Current allowance: 150.00');
    });

    const control = fixture.componentInstance['allowanceControl'];
    control.setValue(10_000_001);
    control.markAsTouched();
    fixture.detectChanges();
    expect(control.invalid).toBe(true);
    http.expectNone((r) => r.url === '/api/StaffProfiles/staff-3/allowance' && r.method === 'PUT');

    control.setValue(150.555);
    fixture.detectChanges();
    expect(control.invalid).toBe(true);

    control.setValue(0);
    expect(control.valid).toBe(true);

    control.setValue(175.5);
    fixture.componentInstance['saveAllowance']();
    const request = http.expectOne((r) => r.url === '/api/StaffProfiles/staff-3/allowance');
    expect(request.request.method).toBe('PUT');
    expect(JSON.parse(request.request.body as string)).toEqual({ id: 'staff-3', amount: 175.5 });
    request.flush(null);
  });
});
