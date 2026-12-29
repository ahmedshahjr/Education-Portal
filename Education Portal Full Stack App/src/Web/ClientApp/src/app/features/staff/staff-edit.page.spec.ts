import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ActivatedRoute, convertToParamMap, provideRouter, Router } from '@angular/router';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { ToastService } from '../../shared/services/toast.service';
import { API_BASE_URL } from '../../web-api-client';
import { StaffEditPage } from './staff-edit.page';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const profile = {
  id: 'staff-1',
  firstName: 'Hina',
  lastName: 'Khan',
  employeeCode: 'EMP-0002-0001',
  campusName: 'North Campus',
  track: 'NonTeaching',
  contractType: 'Permanent',
  dateOfBirth: '1990-05-01',
  joiningDate: '2026-08-01',
  department: 'Accounts',
  designation: 'Clerk',
  shiftRoster: 'Morning',
  eligibleGradeLevels: [],
  subjectSpecialisations: [],
};

const render = async () => {
  TestBed.configureTestingModule({
    imports: [StaffEditPage],
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      provideRouter([]),
      { provide: API_BASE_URL, useValue: '' },
      { provide: ActivatedRoute, useValue: { snapshot: { paramMap: convertToParamMap({ id: 'staff-1' }) } } },
      { provide: ToastService, useValue: { success: vi.fn(), error: vi.fn() } },
    ],
  });
  const fixture = TestBed.createComponent(StaffEditPage);
  const http = TestBed.inject(HttpTestingController);
  vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
  fixture.detectChanges();
  http.expectOne('/api/StaffProfiles/staff-1').flush(json(profile));
  const element = fixture.nativeElement as HTMLElement;
  await vi.waitFor(async () => {
    await fixture.whenStable();
    fixture.detectChanges();
    expect(element.textContent).toContain('Designation');
  });
  return { fixture, http, element };
};

describe('StaffEditPage', () => {
  it('fills the form with the profile and shows only its track', async () => {
    const { element } = await render();

    expect(element.textContent).toContain('EMP-0002-0001');
    expect(element.textContent).not.toContain('Highest qualification');
    expect(element.querySelector<HTMLInputElement>('input[formcontrolname="designation"]')?.value).toBe('Clerk');
  });

  it('sends the change with the same calendar dates', async () => {
    const { fixture, http } = await render();
    fixture.componentInstance.employment.controls.designation.setValue('Senior clerk');

    fixture.componentInstance.save();

    const request = http.expectOne((r) => r.method === 'PUT' && r.url === '/api/StaffProfiles/staff-1');
    expect(JSON.parse(request.request.body as string)).toMatchObject({
      track: 'NonTeaching',
      designation: 'Senior clerk',
      department: 'Accounts',
      dateOfBirth: '1990-05-01',
      joiningDate: '2026-08-01',
    });
  });

  it('sends nothing while a required field is empty', async () => {
    const { fixture, http } = await render();
    fixture.componentInstance.employment.controls.designation.setValue('');

    fixture.componentInstance.save();

    http.expectNone((r) => r.method === 'PUT');
  });
});
