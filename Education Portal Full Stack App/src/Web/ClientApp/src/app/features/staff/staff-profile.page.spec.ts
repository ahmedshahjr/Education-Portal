import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ActivatedRoute, provideRouter } from '@angular/router';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL } from '../../web-api-client';
import { StaffProfilePage } from './staff-profile.page';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const setup = (id: string) => {
  TestBed.configureTestingModule({
    imports: [StaffProfilePage],
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      provideRouter([]),
      { provide: API_BASE_URL, useValue: '' },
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
      fixture.detectChanges();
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
      fixture.detectChanges();
      expect(element.textContent).toContain('85000');
      expect(element.textContent).toContain('Pending');
    });
  });
});
