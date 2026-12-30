import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentRef } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { RightsService } from '../../core/rights/rights.service';
import { closeDialogs } from '../../shared/testing/confirm-question';
import { provideRights } from '../../shared/testing/form-test-helpers';
import { buttonWithText, until } from '../../shared/testing/http-test-helpers';
import { openedDialog, pickOption, typeInto } from '../../shared/testing/render-dialog';
import { AccessRight, API_BASE_URL } from '../../web-api-client';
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
  afterEach(closeDialogs);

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
    const loaded = async (rights: AccessRight[] = [AccessRight.View, AccessRight.Edit]) => {
      TestBed.configureTestingModule({ providers: [provideRights(...rights)] });
      const { fixture, http, element } = setup('hh-1');
      fixture.detectChanges();
      http.expectOne((r) => r.url === '/api/Households/hh-1').flush(json(profile));
      http.expectOne((r) => r.url.startsWith('/api/Students')).flush(json(directory));
      await vi.waitFor(() => expect(fixture.componentInstance['candidates']().map((s) => s.id)).toEqual(['s-2']));
      await until(fixture, () => expect(element.textContent).toContain('Class 1'));
      return { page: fixture.componentInstance, http, element };
    };

    /** Answers the household and the student list that a successful change reloads. */
    const answerReload = (http: HttpTestingController) => {
      http.expectOne((r) => r.url === '/api/Households/hh-1').flush(json(profile));
      http.expectOne((r) => r.url.startsWith('/api/Students')).flush(json(directory));
    };

    it('opens the add form with the students who are not in the household, and reloads after a save', async () => {
      const { element, http } = await loaded();

      buttonWithText(element, 'Add student')!.click();
      const dialog = await openedDialog('app-add-household-student-dialog');
      await pickOption(dialog, 'studentId', 'Sara Khan (Class 3)');
      typeInto(dialog, 'reason', '  Same family  ');
      dialog.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();

      const put = http.expectOne({ method: 'PUT', url: '/api/Households/hh-1/students/s-2' });
      expect(JSON.parse(put.request.body as string)).toEqual({ householdId: 'hh-1', studentId: 's-2', reason: 'Same family' });
      put.flush(null);
      await vi.waitFor(() => answerReload(http));
      http.verify();
    });

    it('removes the student of the row and reloads after a save', async () => {
      const { element, http } = await loaded();

      element.querySelector<HTMLButtonElement>('button[aria-label="Remove Ali Khan from the household"]')!.click();
      const dialog = await openedDialog('app-remove-household-student-dialog');
      expect(dialog.textContent).toContain('Ali Khan');
      typeInto(dialog, 'reason', 'Moved to another family');
      dialog.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();

      const post = http.expectOne({ method: 'POST', url: '/api/Households/hh-1/students/s-1/unlink' });
      expect(JSON.parse(post.request.body as string)).toEqual({ householdId: 'hh-1', studentId: 's-1', reason: 'Moved to another family' });
      post.flush(null);
      await vi.waitFor(() => answerReload(http));
      http.verify();
    });

    it('shows no student actions without the Edit right, and no authority action to someone who is not an administrator', async () => {
      const { element } = await loaded([AccessRight.View]);

      expect(buttonWithText(element, 'Add student')).toBeFalsy();
      expect(buttonWithText(element, 'Find siblings')).toBeFalsy();
      expect(element.querySelector('button[aria-label^="Remove"], button[aria-label^="Change what"]')).toBeNull();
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
