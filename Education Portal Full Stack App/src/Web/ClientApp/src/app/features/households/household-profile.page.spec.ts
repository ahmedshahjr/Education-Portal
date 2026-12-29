import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentRef } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { RightsService } from '../../core/rights/rights.service';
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

  it('offers to delete only an empty household to someone with the Delete right', async () => {
    const rights = { can: () => true };
    TestBed.configureTestingModule({
      imports: [HouseholdProfilePage],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: API_BASE_URL, useValue: '' },
        { provide: RightsService, useValue: rights },
      ],
    });
    const fixture = TestBed.createComponent(HouseholdProfilePage);
    fixture.componentRef.setInput('id', 'hh-1');
    const element = fixture.nativeElement as HTMLElement;
    const http = TestBed.inject(HttpTestingController);
    const deleteButton = () => [...element.querySelectorAll('button')].find((b) => b.textContent?.includes('Delete household'));
    fixture.detectChanges();
    http.expectOne((r) => r.url === '/api/Households/hh-1').flush(json(profile));

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(element.textContent).toContain('HH-A');
    });
    expect(deleteButton()).toBeUndefined();

    fixture.componentInstance['load']();
    http.expectOne((r) => r.url === '/api/Households/hh-1').flush(json({ ...profile, guardians: [], siblings: [] }));

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(deleteButton()).toBeDefined();
    });
  });

  describe('actions', () => {
    const directory = [
      { id: 's-1', firstName: 'Ali', middleName: undefined, lastName: 'Khan', classApplied: 'Class 1', admissionDate: '2026-01-10', guardianPhone: '+923001234567' },
      { id: 's-2', firstName: 'Sara', middleName: undefined, lastName: 'Khan', classApplied: 'Class 3', admissionDate: '2026-01-10', guardianPhone: '+923001234567' },
    ];

    /** Renders the household with its students and the school's students answered. */
    const loaded = async () => {
      const { fixture, http } = setup('hh-1');
      fixture.detectChanges();
      http.expectOne((r) => r.url === '/api/Households/hh-1').flush(json(profile));
      http.expectOne((r) => r.url.startsWith('/api/Students')).flush(json(directory));
      await vi.waitFor(() => expect(fixture.componentInstance['candidates']().map((s) => s.id)).toEqual(['s-2']));
      return { page: fixture.componentInstance, http };
    };

    /** Answers the household and the student list that a successful change reloads. */
    const answerReload = (http: HttpTestingController) => {
      http.expectOne((r) => r.url === '/api/Households/hh-1').flush(json(profile));
      http.expectOne((r) => r.url.startsWith('/api/Students')).flush(json(directory));
    };

    it('adds a student with a reason and reloads the household', async () => {
      const { page, http } = await loaded();

      page['addForm'].patchValue({ studentId: 's-2', reason: '  Same family  ' });
      page['addStudent']();

      const put = http.expectOne({ method: 'PUT', url: '/api/Households/hh-1/students/s-2' });
      expect(JSON.parse(put.request.body as string)).toMatchObject({ householdId: 'hh-1', studentId: 's-2', reason: 'Same family' });
      put.flush(null);
      answerReload(http);
      http.verify();
    });

    it('sends nothing to add a student without a reason', async () => {
      const { page, http } = await loaded();

      page['addForm'].patchValue({ studentId: 's-2' });
      page['addStudent']();

      expect(page['addForm'].controls.reason.hasError('required')).toBe(true);
      http.expectNone({ method: 'PUT' });
    });

    it('removes a student with a reason and reloads the household', async () => {
      const { page, http } = await loaded();

      page['removeForm'].patchValue({ studentId: 's-1', reason: 'Moved to another family' });
      page['removeStudent']();

      const post = http.expectOne({ method: 'POST', url: '/api/Households/hh-1/students/s-1/unlink' });
      expect(JSON.parse(post.request.body as string)).toMatchObject({ householdId: 'hh-1', studentId: 's-1', reason: 'Moved to another family' });
      post.flush(null);
      answerReload(http);
      http.verify();
    });

    it('links a student to the sibling household that the automatic match finds', async () => {
      const { page, http } = await loaded();

      page['findSiblings']('s-2');

      http.expectOne({ method: 'POST', url: '/api/Households/students/s-2/auto-link' }).flush(json({ linked: true, matchingHouseholds: 1 }));
      // The generated client reads the response as a blob, so the reload is requested after a few ticks.
      await vi.waitFor(() => http.expectOne((r) => r.url === '/api/Households/hh-1').flush(json(profile)));
      http.verify();
    });
  });
});
