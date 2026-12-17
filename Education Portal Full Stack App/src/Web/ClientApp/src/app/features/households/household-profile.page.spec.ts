import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentRef } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL } from '../../web-api-client';
import { HouseholdProfilePage } from './household-profile.page';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });
const problem = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/problem+json' });

const profile = {
  id: 'hh-1',
  code: 'HH-A',
  guardians: [
    {
      guardianId: 'g-1',
      guardianName: 'Hina Khan',
      guardianPhone: '+923001234567',
      studentId: 's-1',
      studentName: 'Ali Khan',
      hasLegalCustody: true,
      canCollectStudent: true,
      receivesAcademicNotices: false,
      receivesFinancialNotices: true,
    },
  ],
  siblings: [{ studentId: 's-1', firstName: 'Ali', lastName: 'Khan', classApplied: 'Class 1' }],
};

const setup = (id = 'hh-1') => {
  TestBed.configureTestingModule({
    imports: [HouseholdProfilePage],
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
  });
  const fixture = TestBed.createComponent(HouseholdProfilePage);
  const ref: ComponentRef<HouseholdProfilePage> = fixture.componentRef;
  ref.setInput('id', id);
  return { fixture, http: TestBed.inject(HttpTestingController), element: fixture.nativeElement as HTMLElement };
};

describe('HouseholdProfilePage', () => {
  it('shows the household code, the guardian and the students', async () => {
    const { fixture, http, element } = setup('hh-1');
    fixture.detectChanges();
    http.expectOne((r) => r.url === '/api/Households/hh-1').flush(json(profile));

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      const text = element.textContent ?? '';
      expect(text).toContain('HH-A');
      expect(text).toContain('Hina Khan');
      expect(text).toContain('Ali Khan');
      expect(text).toContain('Class 1');
    });
  });

  it('shows the problem message when the household is not found', async () => {
    const { fixture, http, element } = setup('missing');
    fixture.detectChanges();
    http.expectOne((r) => r.url === '/api/Households/missing').flush(problem({ title: 'Not found' }), { status: 404, statusText: 'Not Found' });

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(element.querySelector('[role="alert"]')?.textContent).toContain('It was not found');
    });
  });
});
