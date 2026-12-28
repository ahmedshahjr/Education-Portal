import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { API_BASE_URL } from '../../web-api-client';
import { HostelWardenDialog, HostelWardenData } from './hostel-warden.dialog';

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const BUILDING = '0190f3a0-0000-7000-8000-000000000010';
const CAMPUS = '0190f3a0-0000-7000-8000-000000000003';
const STAFF = '0190f3a0-0000-7000-8000-000000000030';
const data: HostelWardenData = { buildingId: BUILDING, campusId: CAMPUS };

/** Opens the dialog with the staff list answered, the way the page opens it. */
async function render() {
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
  const fixture = TestBed.createComponent(HostelWardenDialog);
  const http = TestBed.inject(HttpTestingController);
  fixture.detectChanges();
  http
    .expectOne((r) => r.url.startsWith('/api/StaffProfiles') && r.url.includes(`campusId=${CAMPUS}`))
    .flush(blob([{ id: 'staff-profile-id', personId: STAFF, employeeCode: 'E-1', firstName: 'Omar', lastName: 'Staff' }]));
  fixture.detectChanges();
  // The responses are read from a Blob, which takes a moment.
  await vi.waitFor(() => expect(fixture.componentInstance['loadingStaff']()).toBe(false));
  return { fixture, http, close };
}

afterEach(() => {
  document.querySelectorAll('.cdk-overlay-container').forEach((node) => node.replaceChildren());
});

describe('HostelWardenDialog', () => {
  it('loads the staff of the campus as the choices', async () => {
    const { fixture } = await render();

    expect(fixture.componentInstance['staffOptions']()).toHaveLength(1);
    expect(fixture.componentInstance['loadingStaff']()).toBe(false);
  });

  it('offers each person by the person id the server expects, not the staff profile id', async () => {
    const { fixture } = await render();
    fixture.nativeElement.querySelector('.mat-mdc-select-trigger').click();
    fixture.detectChanges();

    (document.querySelector('.cdk-overlay-container mat-option') as HTMLElement).click();

    expect(fixture.componentInstance['form'].controls.staffId.value).toBe(STAFF);
  });

  it('does not send a warden when no member of staff is chosen', async () => {
    const { fixture, http, close } = await render();

    fixture.componentInstance.save();

    http.expectNone((r) => r.method === 'POST');
    expect(fixture.componentInstance['form'].controls.staffId.hasError('required')).toBe(true);
    expect(close).not.toHaveBeenCalled();
  });

  it('names the chosen member of staff as warden of the building and closes', async () => {
    const { fixture, http, close } = await render();
    fixture.componentInstance['form'].setValue({ staffId: STAFF });

    fixture.componentInstance.save();

    const request = http.expectOne((r) => r.method === 'POST' && r.url === `/api/Hostel/buildings/${BUILDING}/wardens`);
    expect(JSON.parse(request.request.body as string)).toEqual({ staffId: STAFF });
    request.flush(blob(STAFF));
    await vi.waitFor(() => expect(close).toHaveBeenCalledWith(true));
  });
});
