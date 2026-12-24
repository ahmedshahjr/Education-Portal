import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it } from 'vitest';
import { settle } from '../../shared/testing/http-test-helpers';
import { RightsService } from '../../core/rights/rights.service';
import { API_BASE_URL } from '../../web-api-client';
import { EmployeeLoansPage } from './employee-loans.page';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });
const CAMPUS = 'campus-1';

const loan = {
  id: 'loan-1',
  staffId: 'staff-1',
  staffName: 'Ali Khan',
  campusId: CAMPUS,
  principal: 1200,
  installmentCount: 2,
  startRecoveryMonth: '2027-01-01',
  reason: 'Medical',
  status: 'Pending',
  remainingBalance: 1200,
  installments: [
    { number: 1, dueMonth: '2027-01-01', amount: 600, isRecovered: false },
    { number: 2, dueMonth: '2027-02-01', amount: 600, isRecovered: false },
  ],
};

function rights(...grants: string[]) {
  return {
    modules: [{ module: 'HrPayroll', rights: grants.map((right) => ({ right, allCampuses: true, campusIds: [] })) }],
    isParent: false,
  };
}

async function render(grants: string[], rows: unknown[] = [loan]) {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
  });
  TestBed.inject(RightsService).load().subscribe();
  const http = TestBed.inject(HttpTestingController);
  http.expectOne('/api/Users/me/rights').flush(json(rights(...grants)));
  await new Promise((resolve) => setTimeout(resolve, 20));
  const fixture = TestBed.createComponent(EmployeeLoansPage);
  fixture.detectChanges();
  http.expectOne('/api/Campuses').flush(json([{ id: CAMPUS, name: 'Main campus' }]));
  http.expectOne((r) => r.url.startsWith('/api/UserDetails')).flush(json([{ id: 'staff-1', firstName: 'Ali', lastName: 'Khan' }]));
  await new Promise((resolve) => setTimeout(resolve, 20));
  http.expectOne((r) => r.url.startsWith('/api/EmployeeLoans')).flush(json(rows));
  await settle(fixture);
  return { fixture, http };
}

describe('EmployeeLoansPage (integration)', () => {
  it('shows the loans of the campus with their balance and status', async () => {
    const { fixture, http } = await render(['View']);

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Ali Khan');
    expect(text).toContain('1200');
    expect(text).toContain('Pending');
    http.verify();
  });

  it('hides the request form and the decision buttons from a user with View only', async () => {
    const { fixture, http } = await render(['View']);

    expect(fixture.nativeElement.querySelectorAll('form').length).toBe(1);
    const buttons = Array.from(fixture.nativeElement.querySelectorAll('button') as NodeListOf<HTMLButtonElement>).map((b) => b.textContent?.trim());
    expect(buttons).toEqual(['Schedule']);
    http.verify();
  });

  it('shows approve and reject only for a pending loan to a user with Approve', async () => {
    const { fixture, http } = await render(['View', 'Approve'], [loan, { ...loan, id: 'loan-2', status: 'Active' }]);

    const buttons = Array.from(fixture.nativeElement.querySelectorAll('button') as NodeListOf<HTMLButtonElement>).map((b) => b.textContent?.trim());
    expect(buttons).toEqual(['Schedule', 'Approve', 'Reject', 'Schedule']);
    http.verify();
  });

  it('does not send a loan with more than 120 instalments', async () => {
    const { fixture, http } = await render(['View', 'Create']);

    const page = fixture.componentInstance;
    page['form'].patchValue({ staffId: 'staff-1', principal: 1000, installmentCount: 121, reason: 'Travel' });
    page['request']();
    fixture.detectChanges();

    http.expectNone((r) => r.method === 'POST' && r.url.startsWith('/api/EmployeeLoans'));
    expect(page['form'].controls.installmentCount.invalid).toBe(true);
    http.verify();
  });
});
