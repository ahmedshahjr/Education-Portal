import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { RightsService } from '../../core/rights/rights.service';
import { API_BASE_URL } from '../../web-api-client';
import { StaffDirectoryPage } from './staff-directory.page';
import { columnFilterChoices, filterColumn } from '../../shared/testing/column-filter';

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

let rights: readonly string[] = [];

const setup = () => {
  TestBed.configureTestingModule({
    imports: [StaffDirectoryPage],
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      provideRouter([]),
      { provide: API_BASE_URL, useValue: '' },
      { provide: RightsService, useValue: { can: (_: unknown, right: string) => rights.includes(right) } },
      { provide: ActivatedRoute, useValue: { snapshot: { get queryParamMap() { return convertToParamMap(requestedCampus ? { campusId: requestedCampus } : {}); } } } },
    ],
  });
  const fixture = TestBed.createComponent(StaffDirectoryPage);
  return { fixture, http: TestBed.inject(HttpTestingController), element: fixture.nativeElement as HTMLElement };
};

/** Renders the directory with the server's list and waits until it shows the first person's code. */
const renderList = async (list: readonly unknown[]) => {
  const rendered = setup();
  rendered.fixture.detectChanges();
  rendered.http.expectOne((r) => r.url === '/api/StaffProfiles').flush(json(list));
  await vi.waitFor(async () => {
    await rendered.fixture.whenStable();
    rendered.fixture.detectChanges();
    expect(rendered.element.textContent).toContain('EMP-0002-0001');
  });
  return rendered;
};

describe('StaffDirectoryPage', () => {
  it('lists the staff with their code, track and campus', async () => {
    const { element } = await renderList([teacher]);

    const text = element.textContent ?? '';
    expect(text).toContain('Hina Khan');
    expect(text).toContain('North Campus');
    expect(text).toContain('24 periods a week');
  });

  it('filters by track, and by the subject or department without the weekly periods', async () => {
    const guard = { ...teacher, id: 'staff-3', firstName: 'Bilal', track: 'NonTeaching', department: 'Security', subjectSpecialisations: [], maxWeeklyPeriods: undefined };
    const { fixture, element } = await renderList([teacher, guard]);

    expect(await columnFilterChoices(fixture, 'Department / Subjects')).toEqual(['Physics', 'Security']);

    await filterColumn(fixture, 'Track', 'Non-teaching');
    expect(element.textContent).toContain('Bilal Khan');
    expect(element.textContent).not.toContain('Hina Khan');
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
    const { element } = await renderList([teacher]);

    const text = element.textContent ?? '';
    for (const shown of ['Physics', 'Expiring soon', 'Active', 'View 360°']) {
      expect(text).toContain(shown);
    }
  });

  it('filters the list by status and compliance', async () => {
    const leaver = { ...teacher, id: 'staff-2', firstName: 'Omar', status: 'Exited', compliance: 'NonCompliant' };
    const { fixture, element } = await renderList([teacher, leaver]);

    await filterColumn(fixture, 'Status', 'Exited');
    await filterColumn(fixture, 'Compliance', 'Non-compliant');

    expect(element.textContent).toContain('Omar Khan');
    expect(element.textContent).not.toContain('Hina Khan');
  });

  it.each([
    ['Create', 'Edit', true],
    ['View', undefined, false],
  ])('links to onboarding and to the edit page only with the right (%s, %s)', async (first, second, shown) => {
    rights = [first, second ?? first];
    try {
      const { element } = await renderList([teacher]);

      expect(element.querySelector('a[href="/staff/onboard"]') !== null).toBe(shown);
      const edit = element.querySelector(`a[href="/staff/${teacher.id}/edit"]`);
      expect(edit?.getAttribute('aria-label')).toBe(shown ? 'Edit Hina Khan' : undefined);
      expect(element.textContent!.includes('Initiate exit')).toBe(shown);
    } finally {
      rights = [];
    }
  });
});
