import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL } from '../../web-api-client';
import { pickupTimeText, TransportRoutePage } from './transport-route.page';

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const ROUTE = '0190f3a0-0000-7000-8000-000000000040';
const CAMPUS = '0190f3a0-0000-7000-8000-000000000003';

const detail = {
  id: ROUTE,
  campusId: CAMPUS,
  name: 'North loop',
  stops: [
    { id: '0190f3a0-0000-7000-8000-000000000041', name: 'North gate', pickupTime: '07:10:00', sequence: 1 },
    { id: '0190f3a0-0000-7000-8000-000000000042', name: 'South gate', pickupTime: '07:40:00', sequence: 2 },
  ],
};

/** Renders the route page for one route id and answers its detail request with `body`, or with `status` when it is refused. */
async function render(body: unknown = detail, status = 200, seats: unknown[] = []) {
  TestBed.configureTestingModule({
    providers: [
      provideRouter([]),
      provideHttpClient(),
      provideHttpClientTesting(),
      { provide: API_BASE_URL, useValue: '' },
    ],
  });
  const fixture = TestBed.createComponent(TransportRoutePage);
  fixture.componentRef.setInput('routeId', ROUTE);
  const http = TestBed.inject(HttpTestingController);
  const element = fixture.nativeElement as HTMLElement;
  fixture.detectChanges();
  const request = http.expectOne(`/api/Transport/routes/${ROUTE}`);
  if (status === 200) {
    request.flush(blob(body));
    // The body is read asynchronously, so the seat request is made a little later.
    await vi.waitFor(() => http.expectOne(`/api/Transport/routes/${ROUTE}/allocations`).flush(blob(seats)));
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(fixture.componentInstance.seats().length).toBe(seats.length);
    });
  } else {
    request.flush(blob({ title: 'Not found' }), { status, statusText: 'Not Found' });
  }
  await vi.waitFor(() => {
    fixture.detectChanges();
    expect(fixture.componentInstance.loading()).toBe(false);
  });
  fixture.detectChanges();
  return { fixture, element };
}

describe('TransportRoutePage (integration)', () => {
  it('shows the route name and its stops in pickup order', async () => {
    const { element } = await render();

    expect(element.querySelector('h2')?.textContent?.trim()).toBe('North loop');
    const rows = Array.from(element.querySelectorAll('tbody tr')).map((row) => row.textContent?.replace(/\s+/g, ' ').trim());
    expect(rows).toHaveLength(2);
    expect(rows[0]).toContain('North gate');
    expect(rows[0]).toContain('07:10');
    expect(rows[1]).toContain('South gate');
    expect(rows[1]).toContain('07:40');
  });

  it('shows the vehicle of the route with its driver and conductor state', async () => {
    const vehicleId = '0190f3a0-0000-7000-8000-000000000070';
    const { fixture, element } = await render({ ...detail, vehicleId });
    const http = TestBed.inject(HttpTestingController);

    await vi.waitFor(() =>
      http
        .expectOne((r) => r.url.startsWith('/api/Transport/vehicles'))
        .flush(blob([{ id: vehicleId, plateNumber: 'LEC-77', driverStatus: 'Expired', conductorStatus: 'NoDriver' }])),
    );
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.querySelector('#transport-route-vehicle')?.parentElement?.textContent).toContain('LEC-77');
    });
    expect(element.textContent).toContain('Clearance expired');
  });

  it('lists the students with a seat on the route, in stop order', async () => {
    const { element } = await render(detail, 200, [
      { id: '0190f3a0-0000-7000-8000-000000000050', studentId: '0190f3a0-0000-7000-8000-000000000051', studentName: 'Amna Nadeem', stopId: '0190f3a0-0000-7000-8000-000000000041', stopName: 'North gate', startedOn: '2026-12-01' },
    ]);

    expect(element.querySelector('#transport-route-passengers')?.textContent).toContain('Passengers');
    expect(element.textContent).toContain('Amna Nadeem');
    expect(element.textContent).toContain('North gate');
  });

  it('ends a seat from its row and reloads the passengers', async () => {
    const seat = {
      id: '0190f3a0-0000-7000-8000-000000000050',
      studentId: '0190f3a0-0000-7000-8000-000000000051',
      studentName: 'Amna Nadeem',
      stopId: '0190f3a0-0000-7000-8000-000000000041',
      stopName: 'North gate',
      startedOn: '2026-12-01',
    };
    const { fixture, element } = await render(detail, 200, [seat]);
    const http = TestBed.inject(HttpTestingController);

    const button = Array.from(element.querySelectorAll('button')).find((b) => b.textContent?.trim() === 'End seat');
    expect(button).toBeDefined();
    button?.click();
    await vi.waitFor(() => expect(document.querySelector('.mm-confirm__item')?.textContent).toBe('Amna Nadeem'));
    http.expectNone(`/api/Transport/routes/${ROUTE}/allocations/${seat.id}`);
    document.querySelector<HTMLButtonElement>('mat-dialog-container .mm-btn-danger')!.click();

    await vi.waitFor(() => http.expectOne(`/api/Transport/routes/${ROUTE}/allocations/${seat.id}`).flush(null, { status: 204, statusText: 'No Content' }));
    await vi.waitFor(() => http.expectOne(`/api/Transport/routes/${ROUTE}/allocations`).flush(blob([])));
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(fixture.componentInstance.seats()).toHaveLength(0);
    });
  });

  it('says the route could not be found when the server refuses it', async () => {
    const { element } = await render(undefined, 404);

    expect(element.querySelector('h2')).toBeNull();
    expect(element.textContent).toContain('This route could not be found.');
  });

  it('links to the roster PDF of the route', async () => {
    const { element } = await render();

    const link = Array.from(element.querySelectorAll('a')).find((a) => a.textContent?.trim() === 'Download roster');
    expect(link?.getAttribute('href')).toBe(`/api/Transport/routes/${ROUTE}/roster.pdf`);
  });

  it('lists who changed the route and when, from the change audit', async () => {
    const { element } = await render();
    const http = TestBed.inject(HttpTestingController);

    http.expectOne(r => r.method === 'GET' && r.url.startsWith('/api/ChangeAudit') && r.url.includes(`entityId=${ROUTE}`)).flush(
      blob([{ occurredAt: '2026-12-01T08:00:00Z', actorUserId: 'u1', actorName: 'Ahmed Shah', entityType: 'TransportRoute', entityId: ROUTE, action: 'Added', changes: '[]' }]),
    );
    await vi.waitFor(() => {
      expect(element.textContent).toContain('Created');
      expect(element.textContent).toContain('Ahmed Shah');
    });
  });

  it('logs a boarding for a seat and lists it for the day', async () => {
    const seat = {
      id: '0190f3a0-0000-7000-8000-000000000050',
      studentId: '0190f3a0-0000-7000-8000-000000000051',
      studentName: 'Amna Nadeem',
      stopId: '0190f3a0-0000-7000-8000-000000000041',
      stopName: 'North gate',
      startedOn: '2026-12-01',
    };
    const { fixture, element } = await render(detail, 200, [seat]);
    const http = TestBed.inject(HttpTestingController);
    http.expectOne(r => r.method === 'GET' && r.url.startsWith(`/api/Transport/routes/${ROUTE}/boardings`)).flush(blob([]));

    const board = Array.from(element.querySelectorAll('button')).find((b) => b.textContent?.trim() === 'Board');
    board?.click();

    const post = http.expectOne(r => r.method === 'POST' && r.url === `/api/Transport/routes/${ROUTE}/boardings`);
    expect(JSON.parse(post.request.body as string)).toMatchObject({ allocationId: seat.id, kind: 'Boarded' });
    post.flush(blob('0190f3a0-0000-7000-8000-000000000060'));
    // The reply is read asynchronously, so the list is asked for a little later.
    await vi.waitFor(() =>
      http.expectOne(r => r.method === 'GET' && r.url.startsWith(`/api/Transport/routes/${ROUTE}/boardings`)).flush(
        blob([{ id: '0190f3a0-0000-7000-8000-000000000060', allocationId: seat.id, studentName: 'Amna Nadeem', kind: 'Boarded', recordedAt: '2026-12-24T07:12:00Z' }]),
      ),
    );
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Got on');
      expect(element.textContent).toContain('Amna Nadeem');
    });
  });

  it('trims the server seconds from a pickup time', () => {
    expect(pickupTimeText('07:10:00')).toBe('07:10');
  });
});
