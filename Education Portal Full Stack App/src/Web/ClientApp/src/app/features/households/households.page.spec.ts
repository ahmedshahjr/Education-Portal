import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter, Router } from '@angular/router';
import { TestBed } from '@angular/core/testing';
import { signal } from '@angular/core';
import { describe, expect, it, vi } from 'vitest';
import { CampusScopeService } from '../../core/campus/campus-scope.service';
import { closeDialogs } from '../../shared/testing/confirm-question';
import { provideRights } from '../../shared/testing/form-test-helpers';
import { buttonWithText, until } from '../../shared/testing/http-test-helpers';
import { openedDialog, typeInto } from '../../shared/testing/render-dialog';
import { AccessRight, API_BASE_URL } from '../../web-api-client';
import { HouseholdsPage } from './households.page';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });
const problem = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/problem+json' });

const household = {
  id: 'hh-1',
  code: 'HH-A',
  primaryGuardianName: 'Hina Khan',
  primaryGuardianPhone: '+923001234567',
  linkedStudentsCount: 2,
  campuses: [],
};

const setup = () => {
  TestBed.configureTestingModule({
    imports: [HouseholdsPage],
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      provideRouter([]),
      { provide: API_BASE_URL, useValue: '' },
    ],
  });
  const fixture = TestBed.createComponent(HouseholdsPage);
  return { fixture, http: TestBed.inject(HttpTestingController), element: fixture.nativeElement as HTMLElement };
};

/** Starts the page with an empty list loaded, so each test starts from the same place. */
const setupWithEmptyList = () => {
  const started = setup();
  started.fixture.detectChanges();
  started.http.expectOne((r) => r.url === '/api/Households').flush(json([]));
  return started;
};

describe('HouseholdsPage', () => {
  it('lists the households with the primary guardian and the student count', async () => {
    const { fixture, http, element } = setup();
    fixture.detectChanges();
    http.expectOne((r) => r.url === '/api/Households').flush(json([household]));

    // The generated client reads the response as a blob, so the rows arrive after a few ticks.
    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      const text = element.textContent ?? '';
      expect(text).toContain('HH-A');
      expect(text).toContain('Hina Khan');
      expect(text).toContain('+923001234567');
      expect(text).toContain('View family');
    });
  });

  it('sends the search to the server, so a student name finds a household whose row does not show it', () => {
    const { fixture, http } = setupWithEmptyList();

    fixture.componentInstance.onSearch('Ali Khan');

    http.expectOne((r) => r.urlWithParams === '/api/Households?search=Ali%20Khan').flush(json([]));
  });

  it('asks the server for the multi-sibling households when the filter is ticked', () => {
    const { fixture, http } = setupWithEmptyList();

    fixture.componentInstance.toggleMultiSiblings(true);

    http.expectOne((r) => r.urlWithParams === '/api/Households?multiSiblingsOnly=true').flush(json([]));
  });

  it('shows the campuses of each household and asks only for the campus chosen in the app', async () => {
    const selected = signal('campus-1');
    TestBed.configureTestingModule({
      imports: [HouseholdsPage],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        { provide: API_BASE_URL, useValue: '' },
        { provide: CampusScopeService, useValue: { selectedId: selected, select: vi.fn() } },
      ],
    });
    const fixture = TestBed.createComponent(HouseholdsPage);
    const http = TestBed.inject(HttpTestingController);
    const element = fixture.nativeElement as HTMLElement;
    fixture.detectChanges();
    http
      .expectOne((r) => r.urlWithParams === '/api/Households?campusId=campus-1')
      .flush(json([{ ...household, campuses: ['Main campus', 'North campus'] }]));

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(element.textContent).toContain('Main campus, North campus');
    });
  });

  it('opens the create form for someone with the Create right, then the new household', async () => {
    TestBed.configureTestingModule({ providers: [provideRights(AccessRight.View, AccessRight.Create)] });
    const { fixture, http, element } = setupWithEmptyList();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    buttonWithText(element, 'Create household')!.click();
    const dialog = await openedDialog('app-new-household-dialog');
    typeInto(dialog, 'code', 'HH-B');
    dialog.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
    http.expectOne({ method: 'POST', url: '/api/Households' }).flush(json('hh-2'));

    await until(fixture, () => expect(navigate).toHaveBeenCalledWith(['/households', 'hh-2']));
    closeDialogs();
  });

  it('offers no create button without the Create right', () => {
    TestBed.configureTestingModule({ providers: [provideRights(AccessRight.View)] });

    expect(buttonWithText(setupWithEmptyList().element, 'Create household')).toBeFalsy();
  });

  it('shows the problem message when the list cannot load', async () => {
    const { fixture, http, element } = setup();
    fixture.detectChanges();
    http.expectOne((r) => r.url === '/api/Households').flush(problem({ title: 'Students module is off' }), { status: 403, statusText: 'Forbidden' });

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(element.querySelector('[role="alert"]')?.textContent).toContain('You do not have permission to do this.');
    });
  });
});
