import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter, Router } from '@angular/router';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { ToastService } from '../../shared/services/toast.service';
import { API_BASE_URL } from '../../web-api-client';
import { StaffOnboardingPage } from './staff-onboarding.page';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const setup = () => {
  TestBed.configureTestingModule({
    imports: [StaffOnboardingPage],
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      provideRouter([]),
      { provide: API_BASE_URL, useValue: '' },
      { provide: ToastService, useValue: { success: vi.fn(), error: vi.fn() } },
    ],
  });
  const fixture = TestBed.createComponent(StaffOnboardingPage);
  const http = TestBed.inject(HttpTestingController);
  vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
  fixture.detectChanges();
  http.expectOne((r) => r.url === '/api/UserDetails').flush(json([]));
  http.expectOne((r) => r.url === '/api/Campuses').flush(json([]));
  return { fixture, http, element: fixture.nativeElement as HTMLElement };
};

describe('StaffOnboardingPage', () => {
  it('shows only the teaching fields on the teaching track', () => {
    const { element } = setup();

    expect(element.textContent).toContain('Highest qualification');
    expect(element.textContent).not.toContain('Designation');
  });

  it('switches to the non-teaching fields and clears the teaching ones', () => {
    const { fixture, element } = setup();
    fixture.componentInstance.employment.controls.highestQualification.setValue('MSc');

    fixture.componentInstance.employment.controls.track.setValue('NonTeaching' as never);
    fixture.detectChanges();

    expect(element.textContent).toContain('Designation');
    expect(element.textContent).not.toContain('Highest qualification');
    expect(fixture.componentInstance.employment.controls.highestQualification.value).toBe('');
  });

  it('refuses a staff member under 18 before any request is sent', () => {
    const { fixture, http } = setup();
    const seventeen = new Date();
    seventeen.setFullYear(seventeen.getFullYear() - 17);
    fixture.componentInstance.employment.controls.dateOfBirth.setValue(seventeen);

    expect(fixture.componentInstance.employment.controls.dateOfBirth.hasError('tooYoung')).toBe(true);
    fixture.componentInstance.save();
    http.expectNone((r) => r.url === '/api/StaffProfiles');
  });

  it('sends the teaching profile and opens the new profile', async () => {
    const { fixture, http } = setup();
    const dob = new Date(1990, 4, 1);
    fixture.componentInstance.form.patchValue({
      person: 'p-1',
      campus: 'c-1',
    });
    fixture.componentInstance.employment.patchValue({
      dateOfBirth: dob,
      highestQualification: 'MSc Mathematics',
      maxWeeklyPeriods: 24,
      substituteEligible: true,
    });

    fixture.componentInstance.save();

    const request = http.expectOne((r) => r.method === 'POST' && r.url === '/api/StaffProfiles');
    const body = JSON.parse(request.request.body as string) as Record<string, unknown>;
    expect(body).toMatchObject({
      userDetailsId: 'p-1',
      campusId: 'c-1',
      track: 'Teaching',
      highestQualification: 'MSc Mathematics',
      maxWeeklyPeriods: 24,
      substituteEligible: true,
    });
    expect(body['department']).toBeUndefined();
    request.flush(json('staff-1'));
  });

  it('sends the eligible grade levels of a teacher', async () => {
    const { fixture, http } = setup();
    fixture.componentInstance.form.patchValue({
      person: 'p-1',
      campus: 'c-1',
    });
    fixture.componentInstance.employment.patchValue({
      dateOfBirth: new Date(1990, 4, 1),
      highestQualification: 'MSc Mathematics',
      maxWeeklyPeriods: 24,
      substituteEligible: true,
      eligibleGradeLevels: ['Prep', 'Class1'] as never,
      subjectSpecialisations: ['Physics', 'Mathematics'] as never,
    });

    fixture.componentInstance.save();

    const request = http.expectOne((r) => r.method === 'POST' && r.url === '/api/StaffProfiles');
    const body = JSON.parse(request.request.body as string) as Record<string, unknown>;
    expect(body['eligibleGradeLevels']).toEqual(['Prep', 'Class1']);
    expect(body['subjectSpecialisations']).toEqual(['Physics', 'Mathematics']);
    request.flush(json('staff-1'));
  });

  const fillRequired = (page: StaffOnboardingPage) => {
    page.form.patchValue({ person: 'p-1', campus: 'c-1' });
    page.employment.patchValue({ dateOfBirth: new Date(1990, 4, 1), highestQualification: 'MSc', maxWeeklyPeriods: 24 });
  };

  it('refuses a biometric PIN with letters and an invalid IBAN before any request', () => {
    const { fixture, http } = setup();
    fillRequired(fixture.componentInstance);

    fixture.componentInstance.employment.controls.biometricPin.setValue('12a');
    fixture.componentInstance.pay.controls.iban.setValue('DE00 1234');
    fixture.componentInstance.save();

    expect(fixture.componentInstance.employment.controls.biometricPin.invalid).toBe(true);
    expect(fixture.componentInstance.pay.controls.iban.invalid).toBe(true);
    http.expectNone((r) => r.url === '/api/StaffProfiles');
  });

  it('saves the staff id, bank account and salary after the profile is created', async () => {
    const { fixture, http } = setup();
    fillRequired(fixture.componentInstance);
    fixture.componentInstance.pay.patchValue({ regionalStaffId: 'EMP-77', iban: 'GB82 WEST 1234 5698 7654 32', monthlySalary: 90000 });

    fixture.componentInstance.save();
    http.expectOne((r) => r.method === 'POST' && r.url === '/api/StaffProfiles').flush(json('staff-1'));

    await vi.waitFor(() => http.expectOne('/api/StaffProfiles/staff-1/secure-details').flush(null));
    await vi.waitFor(() => {
      const salary = http.expectOne('/api/StaffProfiles/staff-1/salary-changes');
      expect(JSON.parse(salary.request.body as string)).toEqual({ staffId: 'staff-1', amount: 90000 });
      salary.flush(json('change-1'));
    });
  });

  it('still sends the salary request when the staff id or bank account is refused', async () => {
    const { fixture, http } = setup();
    fillRequired(fixture.componentInstance);
    fixture.componentInstance.pay.patchValue({ regionalStaffId: 'EMP-77', iban: null, monthlySalary: 90000 });

    fixture.componentInstance.save();
    http.expectOne((r) => r.method === 'POST' && r.url === '/api/StaffProfiles').flush(json('staff-1'));

    await vi.waitFor(() =>
      http.expectOne('/api/StaffProfiles/staff-1/secure-details').flush(json({}), { status: 503, statusText: 'Service Unavailable' }),
    );
    await vi.waitFor(() => http.expectOne('/api/StaffProfiles/staff-1/salary-changes').flush(json('change-1')));
  });

  it('shows why the server refused the save, keeps the input and stays on the page', async () => {
    const { fixture, http, element } = setup();
    fillRequired(fixture.componentInstance);
    fixture.componentInstance.employment.markAsDirty();
    fixture.componentInstance.save();
    http.expectOne((r) => r.method === 'POST' && r.url === '/api/StaffProfiles')
      .flush(json({ errors: { BiometricPin: ['This PIN is already used.'] } }), { status: 400, statusText: 'Bad Request' });

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.querySelector('[role="alert"]')?.textContent).toContain('This PIN is already used.');
    });
    expect(fixture.componentInstance.employment.getRawValue().highestQualification).toBe('MSc');
    expect(fixture.componentInstance.hasUnsavedChanges()).toBe(true);
    expect(TestBed.inject(Router).navigate).not.toHaveBeenCalled();
  });

  it('counts the fields of every section that still need an answer', () => {
    const { fixture, http, element } = setup();

    element.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
    fixture.detectChanges();

    // Person, campus, date of birth, qualification and weekly periods.
    expect(element.querySelector('[role="status"]')!.textContent).toBe('Fields that need attention: 5');
    http.expectNone((r) => r.url === '/api/StaffProfiles');
  });
});
