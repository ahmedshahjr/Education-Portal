import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL, FacilityKind } from '../../web-api-client';
import { FacilitiesPanelComponent } from './facilities-panel.component';
import { FACILITY_KINDS } from './school-page.labels';

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

describe('FacilitiesPanelComponent', () => {
  it('shows one box for each facility the school can have, each with its own label', async () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
    });
    const fixture = TestBed.createComponent(FacilitiesPanelComponent);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne((r) => r.url.startsWith('/api/SchoolFacilities')).flush(blob([]));
    const element = fixture.nativeElement as HTMLElement;

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.querySelectorAll('mat-checkbox').length).toBe(FACILITY_KINDS.length);
    });
    const labels = [...element.querySelectorAll('mat-checkbox')].map((box) => box.textContent?.trim() ?? '');
    expect(labels.every((text) => text.length > 0)).toBe(true);
    expect(new Set(labels).size).toBe(FACILITY_KINDS.length);
  });

  it('asks for confirmation before removing an active facility and reverts on cancel', async () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
    });
    const fixture = TestBed.createComponent(FacilitiesPanelComponent);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    const firstKind: FacilityKind = FACILITY_KINDS[0];
    http.expectOne((r) => r.url.startsWith('/api/SchoolFacilities')).flush(blob([{ kind: firstKind, description: 'Main library' }]));
    const element = fixture.nativeElement as HTMLElement;

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.querySelectorAll('mat-checkbox input').length).toBe(FACILITY_KINDS.length);
    });

    const firstInput = element.querySelector<HTMLInputElement>('mat-checkbox input')!;
    expect(firstInput.checked).toBe(true);

    // Uncheck triggers confirmation dialog instead of silent DELETE
    firstInput.click();
    fixture.detectChanges();
    http.expectNone((r) => r.method === 'DELETE');

    const cancelButton = document.querySelector<HTMLButtonElement>('mat-dialog-container .mm-confirm__cancel');
    expect(cancelButton).not.toBeNull();
    cancelButton!.click();
    fixture.detectChanges();

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(firstInput.checked).toBe(true);
    });
    http.expectNone((r) => r.method === 'DELETE');

    // Uncheck again and confirm removes the facility
    firstInput.click();
    fixture.detectChanges();
    const confirmButton = document.querySelector<HTMLButtonElement>('mat-dialog-container .mm-btn-danger');
    expect(confirmButton).not.toBeNull();
    confirmButton!.click();
    fixture.detectChanges();

    await vi.waitFor(() => {
      const req = http.expectOne((r) => r.method === 'DELETE' && r.url.startsWith('/api/SchoolFacilities'));
      req.flush(null);
    });
    http.expectOne((r) => r.method === 'GET' && r.url.startsWith('/api/SchoolFacilities')).flush(blob([]));
  });
});
