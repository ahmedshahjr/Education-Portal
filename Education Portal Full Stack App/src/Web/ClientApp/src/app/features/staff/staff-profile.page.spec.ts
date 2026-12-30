import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ActivatedRoute, provideRouter } from '@angular/router';
import { TestBed } from '@angular/core/testing';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { RightsService } from '../../core/rights/rights.service';
import { answerYes, closeDialogs } from '../../shared/testing/confirm-question';
import { AccessRight, API_BASE_URL } from '../../web-api-client';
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

const setup = (id: string, rights?: readonly AccessRight[]) => {
  TestBed.configureTestingModule({
    imports: [StaffProfilePage],
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      provideRouter([]),
      { provide: API_BASE_URL, useValue: '' },
      { provide: RightsService, useValue: { can: (_: unknown, right: AccessRight) => rights?.includes(right) ?? true, canAnywhere: () => true, isParent: () => false } },
      { provide: ActivatedRoute, useValue: { snapshot: { paramMap: new Map([['id', id]]) as never } } },
    ],
  });
  const fixture = TestBed.createComponent(StaffProfilePage);
  return { fixture, http: TestBed.inject(HttpTestingController), element: fixture.nativeElement as HTMLElement };
};

afterEach(closeDialogs);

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

  const compensation = async (rights: readonly AccessRight[], changes: unknown[] = []) => {
    const rendered = setup('staff-3', rights);
    const { fixture, http, element } = rendered;
    fixture.detectChanges();
    http.expectOne((r) => r.url === '/api/StaffProfiles/staff-3').flush(
      json(profileOf('staff-3', { employeeCode: 'EMP-0002-0003', firstName: 'Sara', lastName: 'Noor', track: 'Teaching', monthlyAllowance: 150 })),
    );
    http.expectOne((r) => r.url === '/api/StaffProfiles/staff-3/salary-changes').flush(json(changes));
    await vi.waitFor(async () => {
      await fixture.whenStable();
      openTab(fixture, element, 2);
      expect(element.textContent).toContain('Salary changes');
      expect(element.querySelectorAll('li')).toHaveLength(changes.length);
    });
    return rendered;
  };
  const button = (root: ParentNode, text: string) => [...root.querySelectorAll('button')].find((b) => b.textContent?.trim() === text);

  it.each([
    ['Set allowance', 'Set the monthly allowance', '/api/StaffProfiles/staff-3/allowance', '/api/StaffProfiles/staff-3'],
    ['Request change', 'Request a salary change', '/api/StaffProfiles/staff-3/salary-changes', '/api/StaffProfiles/staff-3/salary-changes'],
  ])('opens %s in a dialog and reads the profile again after the save', async (label, title, saved, read) => {
    const { http, element } = await compensation([AccessRight.View, AccessRight.Edit]);
    expect(element.querySelector('form')).toBeNull();

    button(element, label)!.click();
    await vi.waitFor(() => expect(document.querySelector('app-staff-amount-dialog')?.textContent).toContain(title));
    const amount = document.querySelector<HTMLInputElement>('input[formcontrolname="amount"]')!;
    amount.value = '175.5';
    amount.dispatchEvent(new Event('input'));
    document.querySelector<HTMLButtonElement>('mat-dialog-container button[type="submit"]')!.click();

    http.expectOne((r) => r.url === saved && r.method !== 'GET').flush(json('change-1'));
    await vi.waitFor(() => http.expectOne((r) => r.url === read && r.method === 'GET'));
  });

  it('decides a salary change only after the question', async () => {
    const { http, element } = await compensation([AccessRight.View, AccessRight.Approve], [{ id: 'chg-1', amount: 85000, status: 'Pending', requestedAt: '2026-12-20T10:00:00Z' }]);

    button(element, 'Approve')!.click();
    http.expectNone((r) => r.url.includes('/decision'));
    await answerYes('85000');

    const request = await vi.waitFor(() => http.expectOne('/api/StaffProfiles/salary-changes/chg-1/decision'));
    expect(JSON.parse(request.request.body as string)).toEqual({ changeId: 'chg-1', approve: true });
  });

  it('offers no change of the pay and no decision to a viewer', async () => {
    const { element } = await compensation([AccessRight.View], [{ id: 'chg-1', amount: 85000, status: 'Pending', requestedAt: '2026-12-20T10:00:00Z' }]);

    for (const label of ['Set allowance', 'Request change', 'Approve', 'Reject', 'Change ID or bank account']) {
      expect(button(element, label)).toBeUndefined();
    }
  });
});
