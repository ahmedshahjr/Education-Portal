import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { CampusScopeService } from '../../core/campus/campus-scope.service';
import { API_BASE_URL } from '../../web-api-client';
import { StudentDirectoryPage } from './student-directory.page';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const student = {
  id: 'stu-1',
  firstName: 'Ali',
  middleName: undefined,
  lastName: 'Khan',
  classApplied: 'Class 1',
  admissionDate: '2026-12-17',
  guardianPhone: '+923001234567',
};

const profile = {
  id: 'stu-1',
  firstName: 'Ali',
  middleName: undefined,
  lastName: 'Khan',
  phone: undefined,
  dateOfBirth: '2019-03-02',
  gender: 'Male',
  fatherName: 'Imran Khan',
  nationality: 'Pakistani',
  address: 'House 4, Street 9',
  city: 'Lahore',
  classApplied: 'Class 1',
  previousSchool: undefined,
  guardianPhone: '+923001234567',
  admissionDate: '2026-12-17',
  enrolments: [{ classOfferingId: 'co-1', campusId: 'campus-1', level: 'Class1', academicYear: '2026-27' }],
};

const setup = (campusId = 'campus-1') => {
  TestBed.configureTestingModule({
    imports: [StudentDirectoryPage],
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      { provide: API_BASE_URL, useValue: '' },
      { provide: CampusScopeService, useValue: { selectedId: signal(campusId) } },
    ],
  });
  const fixture = TestBed.createComponent(StudentDirectoryPage);
  return { fixture, http: TestBed.inject(HttpTestingController) };
};

describe('StudentDirectoryPage', () => {
  it('lists the students of the selected campus', async () => {
    const { fixture, http } = setup('campus-1');
    fixture.detectChanges();
    http.expectOne((r) => r.url === '/api/Students?campusId=campus-1').flush(json([student]));

    // The generated client reads the response as a blob, so the rows arrive after a few ticks.
    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(fixture.nativeElement.textContent).toContain('Ali Khan');
      expect(fixture.nativeElement.textContent).toContain('Class 1');
    });
    http.verify();
  });

  it('opens a student overview with its enrolments', async () => {
    const { fixture, http } = setup();
    fixture.detectChanges();
    http.expectOne((r) => r.url === '/api/Students?campusId=campus-1').flush(json([student]));

    fixture.componentInstance['open']({
      id: 'stu-1',
      name: 'Ali Khan',
      classApplied: 'Class 1',
      admissionDate: '2026-12-17',
      guardianPhone: '+923001234567',
    });
    http.expectOne('/api/Students/stu-1').flush(json(profile));

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(fixture.nativeElement.textContent).toContain('Imran Khan');
      expect(fixture.nativeElement.textContent).toContain('2026-27');
    });
    http.verify();
  });
});
