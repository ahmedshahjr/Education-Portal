import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { of } from 'rxjs';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL, ClearanceType, NonTeachingDepartment, StaffTrack } from '../../web-api-client';
import { ClearanceRequirementsComponent } from './clearance-requirements.component';

const URL = '/api/CountryPacks/AE/clearance-requirements';
const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });
const workPermit = { id: 'r1', type: 'WorkPermit', track: 'NonTeaching', department: 'Transport' };

const settle = async (fixture: ComponentFixture<unknown>) => {
  await fixture.whenStable();
  // The client reads every response body from a Blob, which takes a few turns of the event loop.
  await new Promise((resolve) => setTimeout(resolve, 30));
  fixture.detectChanges();
};

const setup = async (rows: unknown[] = [workPermit], confirmed = true) => {
  TestBed.configureTestingModule({
    imports: [ClearanceRequirementsComponent],
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      { provide: API_BASE_URL, useValue: '' },
      { provide: MatDialog, useValue: { open: () => ({ afterClosed: () => of(confirmed) }) } },
    ],
  });
  const fixture = TestBed.createComponent(ClearanceRequirementsComponent);
  fixture.componentRef.setInput('code', 'AE');
  fixture.detectChanges();
  const http = TestBed.inject(HttpTestingController);
  http.expectOne(URL).flush(blob(rows));
  await settle(fixture);
  return { fixture, http, component: fixture.componentInstance, element: fixture.nativeElement as HTMLElement };
};

describe('ClearanceRequirementsComponent', () => {
  it('lists the requirements with translated labels', async () => {
    const { element } = await setup();

    expect(element.textContent).toContain('Work permit');
    expect(element.textContent).toContain('Non-teaching');
    expect(element.textContent).toContain('Transport');
  });

  it('adds a requirement for all staff and reloads the list', async () => {
    const { fixture, http, component } = await setup([]);
    component.form.patchValue({ type: ClearanceType.MedicalFitness });
    await settle(fixture);

    (fixture.nativeElement as HTMLElement).querySelector('form')!.dispatchEvent(new Event('submit'));

    const request = http.expectOne((r) => r.method === 'POST' && r.url === URL);
    expect(JSON.parse(request.request.body as string)).toEqual({ type: 'MedicalFitness' });
    request.flush(blob('r2'));
    await settle(fixture);
    http.expectOne(URL).flush(blob([]));
  });

  it('allows a department only for non-teaching staff', async () => {
    const { fixture, component } = await setup([]);
    expect(component.form.controls.department.enabled).toBe(false);

    component.form.patchValue({ track: StaffTrack.NonTeaching });
    await settle(fixture);
    expect(component.form.controls.department.enabled).toBe(true);
    component.form.patchValue({ department: NonTeachingDepartment.Library });

    component.form.patchValue({ track: StaffTrack.Teaching });
    await settle(fixture);
    expect(component.form.controls.department.enabled).toBe(false);
    expect(component.form.getRawValue().department).toBe('');
  });

  it('refuses the same clearance twice before anything is sent', async () => {
    const { fixture, component, element } = await setup();
    component.form.patchValue({ type: ClearanceType.WorkPermit, track: StaffTrack.NonTeaching });
    await settle(fixture);
    component.form.patchValue({ department: NonTeachingDepartment.Transport });
    await settle(fixture);

    expect(component.form.hasError('duplicate')).toBe(true);
    expect(element.textContent).toContain('already required');
  });

  it('removes a requirement after the confirmation', async () => {
    const { fixture, http, element } = await setup();

    element.querySelector<HTMLButtonElement>('button[aria-label="Remove Work permit"]')!.click();

    http.expectOne((r) => r.method === 'DELETE' && r.url === `${URL}/r1`).flush(blob(null));
    await settle(fixture);
    http.expectOne(URL).flush(blob([]));
  });

  it('keeps the requirement when the confirmation is cancelled', async () => {
    const { http, element } = await setup([workPermit], false);

    element.querySelector<HTMLButtonElement>('button[aria-label="Remove Work permit"]')!.click();

    expect(() => http.verify()).not.toThrow();
  });

  it('shows a load error with a retry', async () => {
    TestBed.configureTestingModule({
      imports: [ClearanceRequirementsComponent],
      providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
    });
    const fixture = TestBed.createComponent(ClearanceRequirementsComponent);
    fixture.componentRef.setInput('code', 'AE');
    fixture.detectChanges();
    TestBed.inject(HttpTestingController).expectOne(URL).flush(blob({}), { status: 500, statusText: 'Server Error' });
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect((fixture.nativeElement as HTMLElement).textContent).toContain('could not be loaded');
    });
  });
});
