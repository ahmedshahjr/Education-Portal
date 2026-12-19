import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { FeeSchedulesPage } from './fee-schedules.page';
import { FEE_SCHEDULE_MAX_DUE_DAY } from './fee-schedules.logic';

/** The campus list is read from a blob, so the schedule request follows a moment later. */
const waitForSchedules = (http: HttpTestingController) =>
  vi.waitFor(() => http.expectOne('/api/FeeSchedules?CampusId=campus-1'));

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const tuition = { id: 'head-1', code: 'TUITION', name: 'Tuition', taxClassification: 'ZeroRated', isActive: true };
const schedule = {
  id: 'schedule-1',
  campusId: 'campus-1',
  academicYear: '2026-27',
  level: 'Class1',
  feeHeadId: 'head-1',
  feeHeadCode: 'TUITION',
  amount: 1500,
  currencyCode: 'PKR',
  dueDay: 10,
  lateFeePerDay: 5,
  lateFeeCap: 100,
  siblingDiscountPercent: 10,
};

describe('FeeSchedulesPage (integration)', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<FeeSchedulesPage>;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [FeeSchedulesPage],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(FeeSchedulesPage);
  });

  afterEach(() => http.verify());

  it('shows the schedules of the only campus with the amount and its currency', async () => {
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'Main campus' }]));
    http.expectOne('/api/FeeHeads').flush(json([tuition]));
    await waitForSchedules(http).then((request) => request.flush(json([schedule])));

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('TUITION');
      expect(element.textContent).toContain('PKR 1500.00');
    });
  });

  it('refuses a due day outside the server limit before any request is sent', async () => {
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'Main campus' }]));
    http.expectOne('/api/FeeHeads').flush(json([tuition]));
    await waitForSchedules(http).then((request) => request.flush(json([])));

    const page = fixture.componentInstance;
    page.form.patchValue({ academicYear: '2026-27', feeHeadId: 'head-1', dueDay: FEE_SCHEDULE_MAX_DUE_DAY + 1 });
    page.add();

    expect(page.form.controls.dueDay.invalid).toBe(true);
    http.expectNone((request) => request.method === 'POST');
  });
});
