import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL } from '../../web-api-client';
import { TransportDriverData, TransportDriverDialog } from './transport-driver.dialog';

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const CAMPUS = '0190f3a0-0000-7000-8000-000000000003';
const VEHICLE = '0190f3a0-0000-7000-8000-000000000030';
const PERSON = '0190f3a0-0000-7000-8000-000000000071';

const data: TransportDriverData = {
  campusId: CAMPUS,
  role: 'conductor',
  vehicles: [{ id: VEHICLE, plateNumber: 'CND-9', seatCapacity: 10 } as never],
};

describe('TransportDriverDialog conductor (integration)', () => {
  it('sets the conductor of the chosen vehicle, not the driver', async () => {
    const close = vi.fn();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: API_BASE_URL, useValue: '' },
        { provide: MAT_DIALOG_DATA, useValue: data },
        { provide: MatDialogRef, useValue: { close } },
      ],
    });
    const fixture = TestBed.createComponent(TransportDriverDialog);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    await vi.waitFor(() => http.expectOne(`/api/StaffProfiles?campusId=${CAMPUS}`).flush(
      blob([{ id: 'staff-profile-id', personId: PERSON, firstName: 'Bilal', lastName: 'Khan' }]),
    ));
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Assign a conductor');

    await vi.waitFor(() => expect(fixture.componentInstance['staff']()).toHaveLength(1));
    fixture.detectChanges();
    // The option carries the person id the server expects, not the staff profile id.
    (fixture.nativeElement.querySelectorAll('.mat-mdc-select-trigger')[1] as HTMLElement).click();
    fixture.detectChanges();
    (document.querySelector('.cdk-overlay-container mat-option') as HTMLElement).click();
    fixture.componentInstance['form'].controls.vehicleId.setValue(VEHICLE);
    fixture.componentInstance['save']();

    const request = http.expectOne(r => r.method === 'PUT' && r.url === `/api/Transport/vehicles/${VEHICLE}/conductor`);
    expect(JSON.parse(request.request.body as string)).toMatchObject({ vehicleId: VEHICLE, conductorId: PERSON });
    request.flush(null, { status: 204, statusText: 'No Content' });
    await vi.waitFor(() => expect(close).toHaveBeenCalledWith(true));
  });

  it.each([
    [422, { title: 'A verified clearance is required.' }, 'A verified clearance is required.'],
    [503, '<html>Bad gateway</html>', 'Something went wrong'],
  ])('shows why the server refused the person (%i)', async (status, body, message) => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: API_BASE_URL, useValue: '' },
        { provide: MAT_DIALOG_DATA, useValue: data },
        { provide: MatDialogRef, useValue: { close: vi.fn() } },
      ],
    });
    const fixture = TestBed.createComponent(TransportDriverDialog);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    fixture.componentInstance['form'].patchValue({ vehicleId: VEHICLE, driverId: PERSON });
    fixture.componentInstance['save']();

    http
      .expectOne((r) => r.method === 'PUT')
      .flush(typeof body === 'string' ? new Blob([body]) : blob(body), { status, statusText: 'Refused' });

    await vi.waitFor(() => expect(document.body.textContent).toContain(message));
  });
});
