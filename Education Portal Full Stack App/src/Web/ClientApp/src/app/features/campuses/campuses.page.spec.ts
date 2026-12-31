import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { CampusesPage } from './campuses.page';
import { RightsService } from '../../core/rights/rights.service';
import { AccessRight } from '../../web-api-client';
import { columnFilterChoices, filterColumn } from '../../shared/testing/column-filter';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const STATE = '0190f3a0-0000-7000-8000-00000000000a';
const CITY = '0190f3a0-0000-7000-8000-00000000000b';
const OTHER_STATE = '0190f3a0-0000-7000-8000-00000000000c';
const OTHER_CITY = '0190f3a0-0000-7000-8000-00000000000d';

const campus = {
  id: '0190f3a0-0000-7000-8000-000000000001',
  name: 'Karachi',
  code: '0002',
  displayCode: 'KHI0002',
  kind: 'Other',
  localName: undefined,
  genderPolicy: 'CoEducation',
  details: {
    address: '12 Main Road',
    stateId: STATE,
    stateName: 'Sindh',
    cityId: CITY,
    cityName: 'Karachi',
    postalCode: '75500',
    phones: ['+92 21 1234567', '0300-1234567'],
    website: undefined,
    schoolNumber: 'SN-1',
    shortName: 'KHI',
    principalId: undefined,
    principalName: undefined,
    latitude: 24.8607,
    longitude: 67.0011,
  },
};

const lahore = {
  id: '0190f3a0-0000-7000-8000-000000000002',
  name: 'Lahore',
  code: '0003',
  displayCode: 'LHR0003',
  kind: 'Other',
  localName: undefined,
  genderPolicy: 'CoEducation',
  details: {
    address: '9 Canal Road',
    stateId: OTHER_STATE,
    stateName: 'Punjab',
    cityId: OTHER_CITY,
    cityName: 'Lahore',
    postalCode: '54000',
    phones: ['+92 42 7654321'],
    website: undefined,
    schoolNumber: 'SN-3',
    shortName: 'LHR',
    principalId: undefined,
    principalName: undefined,
    latitude: 31.5204,
    longitude: 74.3587,
  },
};

const locations = {
  countryName: 'Pakistan',
  states: [
    { id: STATE, name: 'Sindh', cities: [{ id: CITY, name: 'Karachi' }] },
    { id: OTHER_STATE, name: 'Punjab', cities: [{ id: OTHER_CITY, name: 'Lahore' }] },
  ],
};

async function render(list: unknown[] = [campus], rights: readonly AccessRight[] = [AccessRight.Create, AccessRight.Edit, AccessRight.Delete]) {
  TestBed.configureTestingModule({
    imports: [CampusesPage],
    providers: [
      provideRouter([]),
      provideHttpClient(),
      provideHttpClientTesting(),
      { provide: RightsService, useValue: { can: (_: unknown, right: AccessRight) => rights.includes(right) } },
    ],
  });
  const http = TestBed.inject(HttpTestingController);
  const fixture = TestBed.createComponent(CampusesPage);
  fixture.detectChanges();

  // The page loads its campuses and the school's country when it opens.
  http.expectOne('/api/Campuses').flush(json(list));
  http.expectOne('/api/Campuses/locations').flush(json(locations));

  const element = fixture.nativeElement as HTMLElement;
  await vi.waitFor(() => {
    fixture.detectChanges();
    expect(element.textContent).toContain('Karachi');
  });
  return { fixture, http, element };
}

describe('CampusesPage', () => {
  beforeEach(() => TestBed.resetTestingModule());
  afterEach(() => {
    TestBed.inject(HttpTestingController).verify();
    document.querySelectorAll('.cdk-overlay-container').forEach((overlay) => overlay.remove());
  });

  it('lists each campus with its address, state and city, and its phone numbers', async () => {
    const { element } = await render();

    expect(element.textContent).toContain('12 Main Road');
    expect(element.textContent).toContain('Sindh');
    expect(element.textContent).toContain('+92 21 1234567 · 0300-1234567');
  });

  it('filters the list by the state and the city on the column headers', async () => {
    const { fixture, element } = await render([campus, lahore]);

    await filterColumn(fixture, 'State or province', 'Punjab');
    expect(element.textContent).toContain('Lahore');
    expect(element.textContent).not.toContain('12 Main Road');

    await filterColumn(fixture, 'State or province');
    await filterColumn(fixture, 'City', 'Karachi');
    expect(element.textContent).toContain('12 Main Road');
    expect(element.textContent).not.toContain('Lahore');
  });

  it('offers the states and the campus types of the list, as the cells name them', async () => {
    const { fixture } = await render([campus, { ...lahore, kind: 'Main' }]);

    expect(await columnFilterChoices(fixture, 'State or province')).toEqual(['Punjab', 'Sindh']);
    expect(await columnFilterChoices(fixture, 'Type')).toEqual(['Campus', 'Main campus']);
  });

  it('opens the add and edit pages, and keeps the main campus from being deleted', async () => {
    const { element } = await render([campus, { ...lahore, kind: 'Main' }]);
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    Array.from(element.querySelectorAll('button')).find((b) => b.textContent?.trim() === 'Add campus')!.click();
    element.querySelector<HTMLButtonElement>('[aria-label="Edit Karachi"]')!.click();

    expect(navigate.mock.calls.map(([commands]) => commands)).toEqual([['/campuses', 'new'], ['/campuses', campus.id, 'edit']]);
    expect(element.querySelector('[aria-label="Delete Lahore"]')).toBeNull();
    expect(element.querySelector('form')).toBeNull();
  });

  it('deletes only after the question, and says why the server refused', async () => {
    const { http, element } = await render();
    element.querySelector<HTMLButtonElement>('[aria-label="Delete Karachi"]')!.click();
    await vi.waitFor(() => expect(document.querySelector('.mm-confirm__item')?.textContent).toBe('Karachi'));
    http.expectNone((r) => r.method === 'DELETE');

    document.querySelector<HTMLButtonElement>('mat-dialog-container .mm-btn-danger')!.click();

    const request = await vi.waitFor(() => http.expectOne({ method: 'DELETE', url: `/api/Campuses/${campus.id}` }));
    request.flush(json({ errors: { Campus: ['Turn off the module grants first.'] } }), { status: 400, statusText: 'Bad Request' });
    await vi.waitFor(() => expect(document.body.textContent).toContain('Turn off the module grants first.'));
  });

  it('shows only the details button without the Create, Edit and Delete rights', async () => {
    const { element } = await render([campus], []);

    expect(element.querySelector('[aria-label="View Karachi"]')).not.toBeNull();
    expect(element.querySelector('[aria-label="Edit Karachi"]')).toBeNull();
    expect(element.querySelector('[aria-label="Delete Karachi"]')).toBeNull();
    expect(element.textContent).not.toContain('Add campus');
  });
});
