import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ActivatedRoute, provideRouter } from '@angular/router';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { RightsService } from '../../core/rights/rights.service';
import { API_BASE_URL } from '../../web-api-client';
import { StaffProfilePage } from './staff-profile.page';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

/** Opens the tab at the given position (0 is the overview) and lets it render. */
const openTab = (fixture: { detectChanges: () => void }, element: HTMLElement, index: number) => {
  element.querySelectorAll<HTMLElement>('[role="tab"]')[index]?.click();
  fixture.detectChanges();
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
    const { fixture, http, element } = setup('staff-4');
    fixture.detectChanges();
    http.expectOne((r) => r.url === '/api/StaffProfiles/staff-4').flush(
      json({
        id: 'staff-4',
        personId: 'person-4',
        campusId: 'campus-1',
        employeeCode: 'EMP-0002-0004',
        firstName: 'Ali',
        lastName: 'Raza',
        campusName: 'North Campus',
        track: 'Teaching',
        contractType: 'Permanent',
        joiningDate: '2026-08-01',
      }),
    );
    http.expectOne((r) => r.url === '/api/StaffProfiles/staff-4/salary-changes').flush(json([]));
    await answer(fixture, http, (u) => u.startsWith('/api/StaffClearances'),
      json([
        { id: 'c-1', staffId: 'person-4', staffName: 'Ali Raza', campusId: 'campus-1', type: 'PoliceClearance', status: 'Verified', standing: 'Verified', expiryDate: '2027-06-30' },
        { id: 'c-2', staffId: 'person-9', staffName: 'Other Person', campusId: 'campus-1', type: 'TeachingPermit', status: 'Pending', standing: 'Pending', expiryDate: null },
      ]),
    );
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
    const { fixture, http, element } = setup('staff-5');
    fixture.detectChanges();
    http.expectOne((r) => r.url === '/api/StaffProfiles/staff-5').flush(
      json({
        id: 'staff-5',
        personId: 'person-5',
        campusId: 'campus-1',
        employeeCode: 'EMP-0002-0005',
        firstName: 'Zara',
        lastName: 'Ahmed',
        campusName: 'North Campus',
        track: 'NonTeaching',
        contractType: 'Contractual',
        joiningDate: '2026-08-01',
      }),
    );
    http.expectOne((r) => r.url === '/api/StaffProfiles/staff-5/salary-changes').flush(json([]));
    fixture.detectChanges();
    await fixture.whenStable();
    await answer(fixture, http, (u) => u.startsWith('/api/StaffClearances'), json([]));
    await answer(fixture, http, (u) => u.startsWith('/api/ExitClearances'),
      json([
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
      ]),
    );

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
});
