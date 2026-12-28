import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { FeeSchedulesPage } from './fee-schedules.page';
import { FEE_SCHEDULE_MAX_DUE_DAY } from './fee-schedules.logic';
import { buttonByText } from './fee-test-helpers';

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
  currencyDecimals: 2,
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

  it('shows the amounts with the minor-unit decimals of the school currency, not a fixed two', async () => {
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'Main campus' }]));
    http.expectOne('/api/FeeHeads').flush(json([tuition]));
    await waitForSchedules(http).then((request) =>
      request.flush(json([{ ...schedule, currencyCode: 'JPY', currencyDecimals: 0, amount: 1500, lateFeePerDay: 5, lateFeeCap: 100 }])),
    );

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('JPY 1500');
      expect(element.textContent).not.toContain('JPY 1500.00');
      expect(element.textContent).toContain('5 / 100');
    });
  });

  it('refuses more decimals than the school currency has before any request is sent', async () => {
    const element = await loadSchedules([{ ...schedule, currencyCode: 'JPY', currencyDecimals: 0 }]);
    const page = fixture.componentInstance;
    page.form.patchValue({ academicYear: '2026-27', feeHeadId: 'head-1', amount: 10.5 });
    page.add();
    fixture.detectChanges();

    expect(element).toBeTruthy();
    expect(page.form.controls.amount.hasError('decimals')).toBe(true);
    http.expectNone((request) => request.method === 'POST');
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

  it('copies the selected year to the next year and reloads the schedules', async () => {
    const element = await loadSchedules([schedule]);
    fixture.componentInstance.yearFilter.set('2026-27');
    fixture.detectChanges();

    buttonByText(element, 'Clone to next year')!.click();

    const clone = http.expectOne('/api/FeeSchedules/clone');
    expect(JSON.parse(clone.request.body as string)).toEqual({
      campusId: 'campus-1',
      fromAcademicYear: '2026-27',
      toAcademicYear: '2027-28',
    });
    clone.flush(json(1));
    await waitForSchedules(http).then((request) => request.flush(json([schedule])));
    expect(fixture.componentInstance.yearFilter()).toBe('2027-28');
  });

  it('keeps the clone button off until one year is selected', async () => {
    const element = await loadSchedules([schedule]);

    expect(buttonByText(element, 'Clone to next year')!.disabled).toBe(true);
    http.expectNone((request) => request.url === '/api/FeeSchedules/clone');
  });

  /** Loads one campus with its fee heads and schedules, and waits until the table is drawn. */
  async function loadSchedules(rows: object[]): Promise<HTMLElement> {
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'Main campus' }]));
    http.expectOne('/api/FeeHeads').flush(json([tuition]));
    await waitForSchedules(http).then((request) => request.flush(json(rows)));
    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('TUITION');
    });
    return element;
  }

  it('edits the amounts of a schedule and reloads the campus schedules', async () => {
    const element = await loadSchedules([schedule]);
    buttonByText(element, 'Edit')!.click();
    fixture.detectChanges();
    fixture.componentInstance.form.controls.amount.setValue(1800);
    buttonByText(element, 'Save changes')!.click();

    const update = http.expectOne('/api/FeeSchedules/schedule-1');
    expect(update.request.method).toBe('PUT');
    expect(JSON.parse(update.request.body as string)).toEqual(expect.objectContaining({ scheduleId: 'schedule-1', amount: 1800 }));
    update.flush(null);
    (await waitForSchedules(http)).flush(json([]));
  });

  it('filters the schedules by academic year without a request', async () => {
    const element = await loadSchedules([schedule, { ...schedule, id: 'schedule-2', academicYear: '2025-26', amount: 1200 }]);
    fixture.componentInstance.yearFilter.set('2025-26');
    fixture.detectChanges();

    expect(element.textContent).toContain('PKR 1200.00');
    expect(element.textContent).not.toContain('PKR 1500.00');
  });

  it('shows the fee breakdown of a grade with the sibling discount from the second child on', async () => {
    const element = await loadSchedules([schedule, { ...schedule, id: 'schedule-2', feeHeadId: 'head-2', feeHeadCode: 'LAB', amount: 500, siblingDiscountPercent: 0 }]);

    buttonByText(element, 'Breakdown')!.click();
    fixture.detectChanges();

    expect(element.textContent).toContain('Fee breakdown for the grade');
    expect(element.textContent).toContain('1500.00');
    expect(element.textContent).toContain('150.00');
    expect(element.textContent).toContain('1350.00');
    expect(element.textContent).toContain('2000.00');
    expect(element.textContent).toContain('1850.00');
  });
});
