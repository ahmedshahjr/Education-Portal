import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { describe, expect, it } from 'vitest';
import { RightsService } from '../../core/rights/rights.service';
import { API_BASE_URL } from '../../web-api-client';
import { FeeConcessionsPage } from './fee-concessions.page';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });
const CONCESSIONS_URL = '/api/FeeConcessions';
const STUDENT = 'student-1';
const CAMPUS = 'campus-1';

const concession = {
  id: 'concession-1',
  studentId: STUDENT,
  campusId: CAMPUS,
  kind: 'Merit',
  status: 'Pending',
  discountType: 'Percent',
  value: 10,
  validFrom: '2027-01-01',
  validTo: '2027-12-31',
  reason: 'Top of class',
  proposedBy: 'Office',
  decisionBy: null,
  decisionReason: null,
};

function rights(...grants: string[]) {
  return {
    modules: [{ module: 'Fees', rights: grants.map((right) => ({ right, allCampuses: true, campusIds: [] })) }],
    isParent: false,
  };
}

async function settle(fixture: ComponentFixture<FeeConcessionsPage>): Promise<void> {
  await new Promise((resolve) => setTimeout(resolve, 20));
  fixture.detectChanges();
}

async function render(grants: string[], rows: unknown[] = [concession]) {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
  });
  TestBed.inject(RightsService).load().subscribe();
  const http = TestBed.inject(HttpTestingController);
  http.expectOne('/api/Users/me/rights').flush(json(rights(...grants)));
  await new Promise((resolve) => setTimeout(resolve, 20));
  const fixture = TestBed.createComponent(FeeConcessionsPage);
  fixture.detectChanges();
  http.expectOne((r) => r.url.startsWith(CONCESSIONS_URL)).flush(json(rows));
  http.expectOne((r) => r.url.startsWith('/api/Students')).flush(json([{ id: STUDENT, firstName: 'Sara', lastName: 'Ahmed' }]));
  http.expectOne('/api/Campuses').flush(json([{ id: CAMPUS, name: 'Main campus' }]));
  await settle(fixture);
  return { fixture, http };
}

describe('FeeConcessionsPage (integration)', () => {
  it('lists the concessions with the student name and status', async () => {
    const { fixture, http } = await render(['View']);

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Sara Ahmed');
    expect(text).toContain('Pending');
    http.verify();
  });

  it('hides the proposal form from a user without the Create right', async () => {
    const { fixture, http } = await render(['View']);

    expect(fixture.nativeElement.querySelector('form')).toBeNull();
    http.verify();
  });

  it('refuses a percentage above 100 before any request is sent', async () => {
    const { fixture, http } = await render(['View', 'Create']);
    const page = fixture.componentInstance;
    page['form'].setValue({
      studentId: STUDENT,
      campusId: CAMPUS,
      kind: 'Merit' as never,
      discountType: 'Percent' as never,
      value: 150,
      validFrom: '2027-01-01',
      validTo: '2027-12-31',
      reason: 'Too much',
    });

    page['propose']();

    http.expectNone({ method: 'POST', url: `${CONCESSIONS_URL}` });
    http.verify();
  });

  it('sends a valid proposal to the server', async () => {
    const { fixture, http } = await render(['View', 'Create']);
    const page = fixture.componentInstance;
    page['form'].setValue({
      studentId: STUDENT,
      campusId: CAMPUS,
      kind: 'Merit' as never,
      discountType: 'Percent' as never,
      value: 10,
      validFrom: '2027-01-01',
      validTo: '2027-12-31',
      reason: 'Top of class',
    });

    page['propose']();

    const create = http.expectOne({ method: 'POST', url: CONCESSIONS_URL });
    expect(JSON.parse(create.request.body as string)).toMatchObject({ studentId: STUDENT, value: 10, reason: 'Top of class' });
    http.verify();
  });
});
