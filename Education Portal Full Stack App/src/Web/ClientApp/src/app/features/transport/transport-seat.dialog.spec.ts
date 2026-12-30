import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { describe, expect, it, vi } from 'vitest';
import { dialogRefStub } from '../../shared/testing/dialog-ref-stub';
import { API_BASE_URL } from '../../web-api-client';
import { RouteStopDto } from '../../web-api-client';
import { TransportSeatData, TransportSeatDialog } from './transport-seat.dialog';

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const ROUTE = '0190f3a0-0000-7000-8000-000000000040';
const CAMPUS = '0190f3a0-0000-7000-8000-000000000003';
const STOP = '0190f3a0-0000-7000-8000-000000000041';
const STUDENT = '0190f3a0-0000-7000-8000-000000000051';

const data: TransportSeatData = {
  routeId: ROUTE,
  campusId: CAMPUS,
  stops: [new RouteStopDto({ id: STOP, name: 'North gate', pickupTime: '07:10:00', sequence: 1, monthlyFee: 0, dropOffTime: undefined })],
};

/** Renders the dialog with its student list answered by the server, and returns what it closes with. */
async function render() {
  const dialogRef = dialogRefStub();
  const { close } = dialogRef;
  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      { provide: API_BASE_URL, useValue: '' },
      { provide: MAT_DIALOG_DATA, useValue: data },
      { provide: MatDialogRef, useValue: dialogRef },
    ],
  });
  const fixture = TestBed.createComponent(TransportSeatDialog);
  const http = TestBed.inject(HttpTestingController);
  fixture.detectChanges();
  await vi.waitFor(() =>
    http.expectOne(`/api/Students?campusId=${CAMPUS}&status=Active`).flush(
      blob([{ id: STUDENT, firstName: 'Amna', lastName: 'Nadeem', classApplied: '5', admissionDate: '2026-04-01', guardianPhone: '' }]),
    ),
  );
  await vi.waitFor(() => {
    fixture.detectChanges();
    expect(fixture.componentInstance['students']()).toHaveLength(1);
  });
  return { fixture, http, close, element: fixture.nativeElement as HTMLElement };
}

describe('TransportSeatDialog (integration)', () => {
  it('lists the campus students and the route stops', async () => {
    const { fixture, element } = await render();

    expect(element.textContent).toContain('Seat a student');
    expect(fixture.componentInstance['data'].stops).toHaveLength(1);
  });

  it('does not send a request while the student or the stop is missing', async () => {
    const { fixture, http } = await render();

    fixture.componentInstance['save']();
    http.expectNone((r) => r.url.includes('allocations'));
    expect(fixture.componentInstance['form'].invalid).toBe(true);
  });

  it('seats the chosen student at the chosen stop and closes with saved', async () => {
    const { fixture, http, close } = await render();
    fixture.componentInstance['form'].setValue({ studentId: STUDENT, stopId: STOP });

    fixture.componentInstance['save']();
    const request = http.expectOne(`/api/Transport/routes/${ROUTE}/allocations`);
    expect(JSON.parse(request.request.body as string)).toEqual({ routeId: ROUTE, stopId: STOP, studentId: STUDENT });
    request.flush(blob('0190f3a0-0000-7000-8000-000000000060'));

    await vi.waitFor(() => expect(close).toHaveBeenCalledWith(true));
  });
});
