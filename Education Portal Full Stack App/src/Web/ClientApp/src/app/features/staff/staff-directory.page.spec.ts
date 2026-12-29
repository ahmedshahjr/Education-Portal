import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL } from '../../web-api-client';
import { StaffDirectoryPage } from './staff-directory.page';

/** The campus a dashboard drill-down names in the URL; null when none. Set by a test before the page is created. */
let requestedCampus: string | null = null;

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const teacher = {
  id: 'staff-1',
  employeeCode: 'EMP-0002-0001',
  firstName: 'Hina',
  lastName: 'Khan',
  track: 'Teaching',
  personId: 'person-1',
  campusId: 'campus-north',
  campusName: 'North Campus',
  phone: '+923001234567',
  subjectSpecialisations: ['Physics'],
  status: 'Active',
  compliance: 'ExpiringSoon',
  contractType: 'Permanent',
  department: undefined,
  maxWeeklyPeriods: 24,
  joiningDate: new Date('2026-08-01'),
};

const setup = () => {
  TestBed.configureTestingModule({
    imports: [StaffDirectoryPage],
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      provideRouter([]),
      { provide: API_BASE_URL, useValue: '' },
      { provide: ActivatedRoute, useValue: { snapshot: { get queryParamMap() { return convertToParamMap(requestedCampus ? { campusId: requestedCampus } : {}); } } } },
    ],
  });
  const fixture = TestBed.createComponent(StaffDirectoryPage);
  return { fixture, http: TestBed.inject(HttpTestingController), element: fixture.nativeElement as HTMLElement };
};

describe('StaffDirectoryPage', () => {
  it('lists the staff with their code, track and campus', async () => {
    const { fixture, http, element } = setup();
    fixture.detectChanges();
    http.expectOne((r) => r.url === '/api/StaffProfiles').flush(json([teacher]));

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      const text = element.textContent ?? '';
      expect(text).toContain('EMP-0002-0001');
      expect(text).toContain('Hina Khan');
      expect(text).toContain('North Campus');
      expect(text).toContain('24 periods a week');
    });
  });

  it('asks the server for one track when a track is chosen', () => {
    const { fixture, http } = setup();
    fixture.detectChanges();
    http.expectOne((r) => r.url === '/api/StaffProfiles').flush(json([]));

    fixture.componentInstance.chooseTrack('NonTeaching' as never);

    http.expectOne((r) => r.urlWithParams === '/api/StaffProfiles?track=NonTeaching').flush(json([]));
  });

  it('shows the problem message when the directory cannot load', async () => {
    const { fixture, http, element } = setup();
    fixture.detectChanges();
    http
      .expectOne((r) => r.url === '/api/StaffProfiles')
      .flush(new Blob([JSON.stringify({ title: 'HR module is off' })], { type: 'application/problem+json' }), { status: 403, statusText: 'Forbidden' });

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(element.querySelector('[role="alert"]')?.textContent).toContain('You do not have permission to do this.');
    });
  });

  it('lists only the campus that the dashboard drill-down names', () => {
    requestedCampus = 'campus-1';
    try {
      const { fixture, http } = setup();
      fixture.detectChanges();
      http.expectOne((r) => r.url === '/api/StaffProfiles?campusId=campus-1').flush(json([]));
    } finally {
      requestedCampus = null;
    }
  });

  it('shows subjects, compliance, status and the row actions', async () => {
    const { fixture, http, element } = setup();
    fixture.detectChanges();
    http.expectOne((r) => r.url === '/api/StaffProfiles').flush(json([teacher]));

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      const text = element.textContent ?? '';
      expect(text).toContain('Physics');
      expect(text).toContain('Expiring soon');
      expect(text).toContain('Active');
      expect(text).toContain('View 360°');
    });
  });

  it('filters the list by status and compliance', async () => {
    const { fixture, http, element } = setup();
    fixture.detectChanges();
    http.expectOne((r) => r.url === '/api/StaffProfiles').flush(json([teacher, { ...teacher, id: 'staff-2', firstName: 'Omar', status: 'Exited', compliance: 'NonCompliant' }]));
    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(element.textContent).toContain('Omar Khan');
    });

    fixture.componentInstance['filterBy']({ status: 'Exited' as never, compliance: 'NonCompliant' as never });
    fixture.detectChanges();
    await fixture.whenStable();

    expect(element.textContent).toContain('Omar Khan');
    expect(element.textContent).not.toContain('Hina Khan');
  });
});
