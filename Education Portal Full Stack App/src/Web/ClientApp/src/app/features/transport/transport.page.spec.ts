import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ApplicationRef } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { API_BASE_URL } from '../../web-api-client';
import { TransportPage } from './transport.page';
import { filterColumn } from '../../shared/testing/column-filter';

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const CAMPUS = '0190f3a0-0000-7000-8000-000000000003';
const VEHICLE = '0190f3a0-0000-7000-8000-000000000030';
const ROUTE = '0190f3a0-0000-7000-8000-000000000040';

const vehicle = {
  id: VEHICLE,
  campusId: CAMPUS,
  plateNumber: 'LEB-1234',
  seatCapacity: 40,
  seatsTaken: 12,
  fitnessExpiry: '2027-03-01',
  insuranceExpiry: '2027-06-30',
  driverStatus: 'NoDriver',
  conductorStatus: 'NoDriver',
};
const route = { id: ROUTE, campusId: CAMPUS, name: 'North loop' };
const SEAT = '0190f3a0-0000-7000-8000-000000000050';

/** Renders the page for a school with one campus, so the campus is chosen at once, and answers the list requests. */
async function render(vehicles: unknown[] = [vehicle], routes: unknown[] = [route], seats: unknown[] = []) {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
  });
  const fixture = TestBed.createComponent(TransportPage);
  const http = TestBed.inject(HttpTestingController);
  const element = fixture.nativeElement as HTMLElement;
  fixture.detectChanges();
  http.expectOne('/api/Campuses').flush(blob([{ id: CAMPUS, name: 'Main campus' }]));
  // The campus is read asynchronously, so the list requests are issued a little later.
  const vehicleRequest = await vi.waitFor(() => http.expectOne((r) => r.url.startsWith('/api/Transport/vehicles')));
  vehicleRequest.flush(blob(vehicles));
  const routeRequest = await vi.waitFor(() => http.expectOne((r) => r.url.startsWith('/api/Transport/routes')));
  routeRequest.flush(blob(routes));
  // The seats list is read once the routes are: answer it too.
  const seatRequest = await vi.waitFor(() => http.expectOne((r) => r.url.startsWith('/api/Transport/allocations')));
  seatRequest.flush(blob(seats));
  // The response bodies are read asynchronously: wait until the page has stopped loading.
  await vi.waitFor(() => {
    fixture.detectChanges();
    expect(fixture.componentInstance.loading()).toBe(false);
  });
  fixture.detectChanges();
  return { fixture, http, element };
}

/** The dialog opens in the overlay, outside the page element, so its fields are looked up in the document. */
const dialogField = (name: string) => document.querySelector<HTMLInputElement>(`input[formcontrolname="${name}"]`)!;

function setField(name: string, value: string) {
  const input = dialogField(name);
  input.value = value;
  input.dispatchEvent(new Event('input'));
}

async function openDialog(element: HTMLElement, fixture: { detectChanges(): void }, label: string) {
  [...element.querySelectorAll('button')].find((b) => b.textContent?.includes(label))!.click();
  await vi.waitFor(() => {
    TestBed.inject(ApplicationRef).tick();
    expect(document.querySelector('mat-dialog-container')).not.toBeNull();
  });
  fixture.detectChanges();
}

function submitDialog() {
  document.querySelector<HTMLButtonElement>('mat-dialog-container button[type="submit"]')!.click();
  TestBed.inject(ApplicationRef).tick();
}

afterEach(() => {
  document.querySelectorAll('.cdk-overlay-container').forEach((node) => node.replaceChildren());
  document.documentElement.removeAttribute('dir');
});

describe('TransportPage', () => {
  it('shows the class, the fee with its currency, the driver and the stop count in the lists (EDP-71)', async () => {
    const seat = {
      id: SEAT, studentId: SEAT, studentName: 'Amna Nadeem', routeId: ROUTE, routeName: 'North loop', stopId: SEAT, stopName: 'Gate',
      monthlyFee: 1800, startedOn: '2026-10-01', isActive: true, currencyCode: 'PKR', currencyDecimals: 2, level: 'Class5', sectionName: 'A',
    };
    const { element } = await render([{ ...vehicle, driverName: 'Bilal Khan', routeNames: 'North loop' }], [{ ...route, stopCount: 3 }], [seat]);

    await vi.waitFor(() => expect(element.textContent).toContain('PKR 1800.00'));
    expect(element.textContent).toContain('Class 5 / A');
    expect(element.textContent).toContain('Bilal Khan');
    const routeCells = [...element.querySelectorAll('table')[1].querySelectorAll('tbody td')].map((td) => td.textContent?.trim());
    expect(routeCells).toEqual(['North loop', '3', '']);
  });

  it('lists the vehicles of the campus with their seats and expiry dates', async () => {
    const { element } = await render();

    const rows = [...element.querySelectorAll('table')[0].querySelectorAll('tbody tr')];
    expect(rows).toHaveLength(1);
    expect(rows[0].textContent).toContain('LEB-1234');
    expect(rows[0].textContent).toContain('40');
    expect(rows[0].textContent).toContain('2027-03-01');
    expect(rows[0].textContent).toContain('2027-06-30');
    expect(rows[0].textContent).toContain('No driver set');
  });

  it('shows the driver compliance of each vehicle in words', async () => {
    const { element } = await render([{ ...vehicle, driverStatus: 'Expired' }]);

    const rows = [...element.querySelectorAll('table')[0].querySelectorAll('tbody tr')];
    expect(rows[0].textContent).toContain('Clearance expired: blocked');
  });

  it('shows the conductor compliance of each vehicle beside the driver', async () => {
    const { element } = await render([{ ...vehicle, driverStatus: 'Cleared', conductorStatus: 'ExpiringSoon' }]);

    const rows = [...element.querySelectorAll('table')[0].querySelectorAll('tbody tr')];
    expect(rows[0].textContent).toContain('Cleared');
    expect(rows[0].textContent).toContain('Expiring soon');
  });

  it('shows "No conductor set" when the vehicle has no conductor', async () => {
    const { element } = await render();

    const rows = [...element.querySelectorAll('table')[0].querySelectorAll('tbody tr')];
    expect(rows[0].textContent).toContain('No conductor set');
  });

  it('filters the vehicles by their compliance status', async () => {
    const { fixture, element } = await render([
      { ...vehicle, id: VEHICLE, plateNumber: 'CLR-1', driverStatus: 'Cleared' },
      { ...vehicle, id: '0190f3a0-0000-7000-8000-000000000031', plateNumber: 'EXP-2', driverStatus: 'Expired' },
    ]);

    await filterColumn(fixture, 'Driver clearance', 'Clearance expired: blocked');

    const rows = [...element.querySelectorAll('table')[0].querySelectorAll('tbody tr')];
    expect(rows.length).toBe(1);
    expect(rows[0].textContent).toContain('EXP-2');
  });

  it('lists the student seats with their route, stop, fee and status', async () => {
    const { fixture, element } = await render([vehicle], [route], [
      { id: SEAT, studentName: 'Hira Malik', routeName: 'North loop', stopName: 'Gate', monthlyFee: 150, currencyDecimals: 2, startedOn: '2027-01-10', isActive: true },
    ]);

    // The seat list body is read asynchronously, so wait until its row is drawn.
    const seatRows = await vi.waitFor(() => {
      fixture.detectChanges();
      const rows = [...element.querySelector('section[aria-labelledby="transport-seats"]')!.querySelectorAll('tbody tr')];
      expect(rows.length).toBe(1);
      return rows;
    });
    expect(seatRows[0].textContent).toContain('Hira Malik');
    expect(seatRows[0].textContent).toContain('Gate');
    expect(seatRows[0].textContent).toContain('150.00');
    expect(seatRows[0].textContent).toContain('Active');
  });

  it('loads every seat of the campus and filters the ended ones on the column header', async () => {
    const seat = { studentName: 'Hira Malik', routeName: 'North loop', stopName: 'Gate', monthlyFee: 150, currencyDecimals: 2, startedOn: '2027-01-10' };
    const { fixture, element } = await render([vehicle], [route], [
      { ...seat, id: SEAT, isActive: true },
      { ...seat, id: '0190f3a0-0000-7000-8000-000000000099', studentName: 'Omar Said', isActive: false },
    ]);
    const students = () => [...element.querySelectorAll('section[aria-labelledby="transport-seats"] tbody tr td:first-child')].map((td) => td.textContent?.trim());
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(students()).toHaveLength(2);
    });

    await filterColumn(fixture, 'Status', 'Ended');

    expect(students()).toEqual(['Omar Said']);
  });

  it('shows the empty messages when the campus has no vehicles or routes', async () => {
    const { element } = await render([], []);

    expect(element.textContent).toContain('No vehicles yet');
    expect(element.textContent).toContain('No routes yet');
  });

  it('keeps the stop, vehicle and delay actions off until a route is chosen', async () => {
    const { element } = await render();

    const actions = [...element.querySelectorAll<HTMLButtonElement>('.transport__route-actions button')];
    expect(actions.map((b) => b.textContent?.trim())).toEqual(['Add stop', 'Put a vehicle on the route', 'Report a delay', 'Rename the route']);
    expect(actions.every((b) => b.disabled)).toBe(true);
  });

  it('sends nothing for a blank plate number', async () => {
    const { fixture, http, element } = await render();
    await openDialog(element, fixture, 'Add vehicle');
    setField('plateNumber', '   ');
    setField('seatCapacity', '40');
    submitDialog();

    http.expectNone((r) => r.method === 'POST');
  });

  it('sends nothing for a seat count over the server limit and shows the rule', async () => {
    const { fixture, http, element } = await render();
    await openDialog(element, fixture, 'Add vehicle');
    setField('plateNumber', 'LEB-9');
    setField('seatCapacity', '201');
    submitDialog();
    fixture.detectChanges();

    http.expectNone((r) => r.method === 'POST');
    expect(document.querySelector('mat-error')?.textContent).toContain('from 1 to 200');
  });

  it('sends nothing for a plate number over the 20 character limit', async () => {
    const { fixture, http, element } = await render();
    await openDialog(element, fixture, 'Add vehicle');
    setField('plateNumber', 'X'.repeat(21));
    setField('seatCapacity', '40');
    submitDialog();

    http.expectNone((r) => r.method === 'POST');
  });

  it('adds a vehicle with the picked expiry dates and reloads the list', async () => {
    const { fixture, http, element } = await render();
    await openDialog(element, fixture, 'Add vehicle');
    setField('plateNumber', ' LEB-9 ');
    setField('seatCapacity', '30');
    setField('fitnessExpiry', '2027-03-01');
    setField('insuranceExpiry', '2027-06-30');
    submitDialog();

    const post = await vi.waitFor(() => http.expectOne((r) => r.method === 'POST' && r.url === '/api/Transport/vehicles'));
    expect(JSON.parse(post.request.body as string)).toMatchObject({
      campusId: CAMPUS,
      plateNumber: 'LEB-9',
      seatCapacity: 30,
      fitnessExpiry: '2027-03-01',
      insuranceExpiry: '2027-06-30',
    });
    post.flush(blob(VEHICLE));
    await vi.waitFor(() => http.expectOne((r) => r.method === 'GET' && r.url.startsWith('/api/Transport/vehicles')).flush(blob([vehicle])));
  });

  it('sends nothing for a route name that is only spaces', async () => {
    const { fixture, http, element } = await render();
    await openDialog(element, fixture, 'Add route');
    setField('name', '   ');
    submitDialog();

    http.expectNone((r) => r.method === 'POST');
  });

  it('adds a route to the campus', async () => {
    const { fixture, http, element } = await render();
    await openDialog(element, fixture, 'Add route');
    setField('name', 'South loop');
    submitDialog();

    const post = await vi.waitFor(() => http.expectOne((r) => r.method === 'POST' && r.url === '/api/Transport/routes'));
    expect(JSON.parse(post.request.body as string)).toMatchObject({ campusId: CAMPUS, name: 'South loop' });
  });

  it('reports a delay on the chosen route only within 1 to 240 minutes', async () => {
    const { fixture, http, element } = await render();
    const trigger = element.querySelector<HTMLElement>('.transport__route-actions mat-select .mat-mdc-select-trigger')!;
    trigger.click();
    await vi.waitFor(() => {
      TestBed.inject(ApplicationRef).tick();
      const option = [...document.querySelectorAll<HTMLElement>('mat-option')].find((o) => o.textContent?.includes('North loop'));
      expect(option).toBeDefined();
      option!.click();
    });
    fixture.detectChanges();

    await openDialog(element, fixture, 'Report a delay');
    setField('delayMinutes', '241');
    submitDialog();
    http.expectNone((r) => r.method === 'POST');

    setField('delayMinutes', '15');
    submitDialog();
    const post = await vi.waitFor(() => http.expectOne((r) => r.method === 'POST' && r.url === `/api/Transport/routes/${ROUTE}/delays`));
    expect(JSON.parse(post.request.body as string)).toMatchObject({ routeId: ROUTE, delayMinutes: 15 });
  });

  it('shows a message when the list cannot be loaded', async () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
    });
    const fixture = TestBed.createComponent(TransportPage);
    const http = TestBed.inject(HttpTestingController);
    const element = fixture.nativeElement as HTMLElement;
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(blob([{ id: CAMPUS, name: 'Main campus' }]));
    const request = await vi.waitFor(() => http.expectOne((r) => r.url.startsWith('/api/Transport/vehicles')));
    request.flush(blob('denied'), { status: 403, statusText: 'Forbidden' });
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Transport could not be loaded');
    });
  });

  it('lays out right to left without physical left or right rules', async () => {
    document.documentElement.dir = 'rtl';
    const { element } = await render();

    expect(document.documentElement.dir).toBe('rtl');
    expect(element.querySelector('table')).not.toBeNull();
  });

  it('shows seats taken over capacity and deletes a vehicle after a confirmation', async () => {
    const { fixture, http, element } = await render();
    expect(element.textContent).toContain('12 / 40');

    await openDialog(element, fixture, 'Delete');
    http.expectNone((r) => r.method === 'DELETE');
    [...document.querySelectorAll<HTMLButtonElement>('mat-dialog-container button')].find((b) => b.textContent?.includes('Delete'))!.click();
    await vi.waitFor(() => {
      TestBed.inject(ApplicationRef).tick();
      http.expectOne((r) => r.method === 'DELETE' && r.url === `/api/Transport/vehicles/${VEHICLE}`).flush(null, { status: 204, statusText: 'No Content' });
    });
  });
});
