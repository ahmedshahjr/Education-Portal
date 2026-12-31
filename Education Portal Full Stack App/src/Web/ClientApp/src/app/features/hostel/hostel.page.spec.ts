import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ApplicationRef } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { AccessRight, API_BASE_URL, SchoolGenderPolicy } from '../../web-api-client';
import { HostelPage } from './hostel.page';
import { provideRights } from '../../shared/testing/form-test-helpers';
import { filterColumn } from '../../shared/testing/column-filter';

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const CAMPUS = '0190f3a0-0000-7000-8000-000000000003';
const BUILDING = '0190f3a0-0000-7000-8000-000000000010';
const ROOM = '0190f3a0-0000-7000-8000-000000000011';
const STUDENT = '0190f3a0-0000-7000-8000-000000000020';

const building = { id: BUILDING, campusId: CAMPUS, name: 'Boys House', genderPolicy: 'BoysOnly' };
const room = { id: ROOM, buildingId: BUILDING, roomNumber: 'B-101', bedCapacity: 2 };

/** Renders the page for a school with one campus, so the campus is chosen at once, and answers the building request. */
async function render(buildings: unknown[] = [building], rights: readonly AccessRight[] = Object.values(AccessRight)) {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }, provideRights(...rights)],
  });
  const fixture = TestBed.createComponent(HostelPage);
  const http = TestBed.inject(HttpTestingController);
  const element = fixture.nativeElement as HTMLElement;
  fixture.detectChanges();
  http.expectOne('/api/Campuses').flush(blob([{ id: CAMPUS, name: 'Main campus' }]));
  const buildingRequest = await vi.waitFor(() => http.expectOne((r) => r.url.startsWith('/api/Hostel/buildings')));
  buildingRequest.flush(blob(buildings));
  await vi.waitFor(() => {
    fixture.detectChanges();
    expect(fixture.componentInstance.loading()).toBe(false);
  });
  fixture.detectChanges();
  return { fixture, http, element };
}

/** The dialog opens in the overlay, outside the page element, so its fields are looked up in the document. */
function setDialogInput(name: string, value: string) {
  const input = document.querySelector<HTMLInputElement>(`input[formcontrolname="${name}"]`)!;
  input.value = value;
  input.dispatchEvent(new Event('input'));
}

afterEach(() => {
  document.querySelectorAll('.cdk-overlay-container').forEach((node) => node.replaceChildren());
});

describe('HostelPage', () => {
  it('filters the buildings by gender policy and the rooms by occupancy', async () => {
    const { fixture, element } = await render([building, { ...building, id: '0190f3a0-0000-7000-8000-000000000012', name: 'Girls House', genderPolicy: SchoolGenderPolicy.GirlsOnly }]);
    const page = fixture.componentInstance;

    const names = () => [...element.querySelectorAll('section[aria-labelledby="hostel-buildings"] tr.mat-mdc-row td:first-child')].map((td) => td.textContent?.trim());

    await filterColumn(fixture, 'Gender policy', 'Girls only');
    expect(names()).toEqual(['Girls House']);
    await filterColumn(fixture, 'Gender policy');
    expect(names()).toHaveLength(2);

    page.rooms.set([
      { id: '1', roomNumber: 'A', bedCapacity: 2, occupied: 2, monthlyRate: null, currencyCode: undefined, currencyDecimals: 2 },
      { id: '2', roomNumber: 'B', bedCapacity: 2, occupied: 1, monthlyRate: null, currencyCode: undefined, currencyDecimals: 2 },
    ]);
    page.occupancyFilter.set('free');
    expect(page.visibleRooms().map((r) => r.roomNumber)).toEqual(['B']);
    page.occupancyFilter.set('full');
    expect(page.visibleRooms().map((r) => r.roomNumber)).toEqual(['A']);
  });

  it('lists the buildings of the campus with their gender policy', async () => {
    const { element } = await render();

    const rows = [...element.querySelectorAll('table')[0].querySelectorAll('tbody tr')];
    expect(rows).toHaveLength(1);
    expect(rows[0].textContent).toContain('Boys House');
    expect(rows[0].textContent).toContain('Boys only');
  });

  it.each([
    [AccessRight.Create, ['Add building']],
    [AccessRight.Edit, ['Edit']],
    [AccessRight.Delete, ['Delete']],
  ])('shows only the building buttons of the right %s', async (right, expected) => {
    const { element } = await render([building], [AccessRight.View, right]);

    const shown = [...element.querySelectorAll('section[aria-labelledby="hostel-buildings"] button')].map((button) => button.textContent!.trim());

    expect(shown.filter((text) => ['Add building', 'Edit', 'Delete'].includes(text))).toEqual(expected);
  });

  it('shows the rooms of a picked building with the beds in use', async () => {
    const { fixture, http, element } = await render();

    const buildingRow = element.querySelectorAll('table')[0].querySelector('tbody tr') as HTMLElement;
    buildingRow.querySelector('td')!.click();
    const roomRequest = await vi.waitFor(() => http.expectOne((r) => r.url.startsWith('/api/Hostel/rooms')));
    roomRequest.flush(blob([room]));
    const bedRequest = await vi.waitFor(() => http.expectOne((r) => r.url.startsWith('/api/Hostel/allocations')));
    bedRequest.flush(blob([{ id: '0190f3a0-0000-7000-8000-000000000030', roomId: ROOM, studentId: STUDENT, startedOn: '2026-04-01', endedOn: null }]));
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('B-101');
    });

    const roomRow = [...element.querySelectorAll('table')[1].querySelectorAll('tbody tr')][0];
    expect(roomRow.textContent).toContain('1 / 2');
  });

  it('lists the boarders of a picked room with the student names from the directory', async () => {
    const { fixture, http, element } = await render();
    const students = await vi.waitFor(() => http.expectOne((r) => r.url.startsWith('/api/Students?campusId=')));
    students.flush(blob([{ id: STUDENT, firstName: 'Ali', lastName: 'Khan', classApplied: 'Class 1', guardianPhone: '+15555550100' }]));

    (element.querySelectorAll('table')[0].querySelector('tbody tr') as HTMLElement).querySelector('td')!.click();
    http.expectOne((r) => r.url.startsWith('/api/Hostel/rooms')).flush(blob([room]));
    // The room list counts the open beds of each room first: answer that request with no boarders.
    const counts = await vi.waitFor(() => {
      const found = http.match((r) => r.url.startsWith('/api/Hostel/allocations'));
      expect(found.length).toBeGreaterThan(0);
      return found;
    });
    counts.forEach((request) => request.flush(blob([])));
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('B-101');
    });
    [...element.querySelectorAll('table')[1].querySelectorAll('tbody tr')][0].querySelector('td')!.click();
    http.expectOne((r) => r.url.startsWith('/api/Hostel/allocations')).flush(
      blob([{ id: '0190f3a0-0000-7000-8000-000000000030', roomId: ROOM, studentId: STUDENT, startedOn: '2026-04-01', endedOn: null }]),
    );
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Ali Khan');
    });
  });

  it('adds a building to the campus and refuses a blank name before any request', async () => {
    const { element, http, fixture } = await render([]);

    [...element.querySelectorAll('button')].find((b) => b.textContent?.includes('Add building'))!.click();
    await vi.waitFor(() => {
      TestBed.inject(ApplicationRef).tick();
      expect(document.querySelector('mat-dialog-container')).not.toBeNull();
    });
    fixture.detectChanges();

    document.querySelector<HTMLButtonElement>('mat-dialog-container button[type="submit"]')!.click();
    TestBed.inject(ApplicationRef).tick();
    http.expectNone((r) => r.method === 'POST');

    setDialogInput('name', 'Girls House');
    document.querySelector<HTMLButtonElement>('mat-dialog-container button[type="submit"]')!.click();
    TestBed.inject(ApplicationRef).tick();
    const post = http.expectOne((r) => r.method === 'POST' && r.url === '/api/Hostel/buildings');
    expect(JSON.parse(post.request.body as string)).toEqual({ campusId: CAMPUS, name: 'Girls House', genderPolicy: 'CoEducation' });
    post.flush(blob(BUILDING));
  });
});
