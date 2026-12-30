import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { dialogRefStub } from '../../shared/testing/dialog-ref-stub';
import { API_BASE_URL, ClearanceType, NonTeachingDepartment, StaffTrack } from '../../web-api-client';
import { ClearanceRequirementDialog } from './clearance-requirement.dialog';

const URL = '/api/CountryPacks/AE/clearance-requirements';
const workPermit = { id: 'r1', type: 'WorkPermit', track: 'NonTeaching', department: 'Transport' };

const setup = async () => {
  const dialogRef = dialogRefStub();
  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      { provide: API_BASE_URL, useValue: '' },
      { provide: MAT_DIALOG_DATA, useValue: { code: 'AE', requirements: [workPermit] } },
      { provide: MatDialogRef, useValue: dialogRef },
    ],
  });
  const fixture = TestBed.createComponent(ClearanceRequirementDialog);
  await fixture.whenStable();
  const element = fixture.nativeElement as HTMLElement;
  const save = () => {
    element.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
    fixture.detectChanges();
  };
  return { fixture, element, save, dialogRef, form: fixture.componentInstance.form, http: TestBed.inject(HttpTestingController) };
};

describe('ClearanceRequirementDialog', () => {
  afterEach(() => TestBed.inject(HttpTestingController).verify());

  it('allows a department only for non-teaching staff', async () => {
    const { fixture, form } = await setup();
    expect(form.controls.department.enabled).toBe(false);

    form.patchValue({ track: StaffTrack.NonTeaching });
    await fixture.whenStable();
    expect(form.controls.department.enabled).toBe(true);
    form.patchValue({ department: NonTeachingDepartment.Library });

    form.patchValue({ track: StaffTrack.Teaching });
    await fixture.whenStable();
    expect(form.controls.department.enabled).toBe(false);
    expect(form.getRawValue().department).toBe('');
  });

  it('refuses the same clearance twice before anything is sent', async () => {
    const { fixture, form, element, save } = await setup();
    form.patchValue({ type: ClearanceType.WorkPermit, track: StaffTrack.NonTeaching });
    await fixture.whenStable();
    form.patchValue({ department: NonTeachingDepartment.Transport });

    save();

    expect(form.hasError('duplicate')).toBe(true);
    expect(element.textContent).toContain('already required');
  });

  it('shows the server message and keeps the input when a save is refused', async () => {
    const { fixture, form, element, save, http, dialogRef } = await setup();
    form.patchValue({ type: ClearanceType.MedicalFitness });
    save();

    http
      .expectOne((r) => r.method === 'POST' && r.url === URL)
      .flush(new Blob([JSON.stringify({ errors: { Type: ['This clearance is required already.'] } })]), { status: 400, statusText: 'Bad Request' });

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.querySelector('[role="alert"]')?.textContent).toContain('This clearance is required already.');
    });
    expect(form.getRawValue().type).toBe('MedicalFitness');
    expect(dialogRef.close).not.toHaveBeenCalled();
  });
});
