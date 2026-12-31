import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { describe, expect, it, vi } from 'vitest';
import { dialogRefStub } from '../../shared/testing/dialog-ref-stub';
import { API_BASE_URL } from '../../web-api-client';
import { TransportFormData, TransportFormDialog } from './transport-form.dialog';

const ROUTE = '0190f3a0-0000-7000-8000-000000000040';

const data: TransportFormData = {
  kind: 'stop',
  campuses: [],
  campusId: null,
  routeId: ROUTE,
  routes: [],
  vehicles: [],
};

/** Renders the add-stop form and returns the parts a test drives. */
function render() {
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
  const fixture = TestBed.createComponent(TransportFormDialog);
  fixture.detectChanges();
  const http = TestBed.inject(HttpTestingController);
  const form = fixture.componentInstance['form'];
  return { fixture, http, form, close, element: fixture.nativeElement as HTMLElement };
}

describe('TransportFormDialog stop fee (integration)', () => {
  it('shows the monthly fee field on the add-stop form', () => {
    const { element } = render();

    expect(element.textContent).toContain('Monthly fee for a seat');
  });

  it('refuses a fee above the server limit before any request is sent', () => {
    const { fixture, http, form } = render();
    form.patchValue({ name: 'Main gate', pickupTime: '07:10', sequence: 1, monthlyFee: 100001 });
    fixture.detectChanges();

    expect(form.controls.monthlyFee.hasError('max')).toBe(true);
    form.controls.monthlyFee.markAsTouched();
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Enter a fee from 0 to 100,000');
    fixture.componentInstance['save']();
    http.expectNone(`/api/Transport/routes/${ROUTE}/stops`);
  });

  it('sends the monthly fee with the new stop', async () => {
    const { fixture, http, form, close } = render();
    form.patchValue({ name: 'Main gate', pickupTime: '07:10', sequence: 1, monthlyFee: 150, dropOffTime: '14:15' });
    fixture.componentInstance['save']();

    const request = http.expectOne(r => r.method === 'POST' && r.url.endsWith(`/routes/${ROUTE}/stops`));
    expect(JSON.parse(request.request.body as string)).toMatchObject({ name: 'Main gate', monthlyFee: 150, dropOffTime: '14:15:00' });
    request.flush(new Blob(['{}'], { type: 'application/json' }));
    await vi.waitFor(() => expect(close).toHaveBeenCalled());
  });
});
