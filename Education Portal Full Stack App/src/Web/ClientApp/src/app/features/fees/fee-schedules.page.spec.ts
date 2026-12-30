import { HttpTestingController } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { AccessRight } from '../../web-api-client';
import { ALL_RIGHTS, confirmQuestion, financeProviders } from '../finance-shared/finance-test-helpers';
import { FeeSchedulesPage } from './fee-schedules.page';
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

  beforeEach(() => createPage());

  function createPage(rights: readonly AccessRight[] = ALL_RIGHTS): void {
    TestBed.resetTestingModule();
    TestBed.configureTestingModule({ imports: [FeeSchedulesPage], providers: financeProviders(rights) });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(FeeSchedulesPage);
  }

  afterEach(() => {
    http.verify();
    document.querySelectorAll('.cdk-overlay-container').forEach((overlay) => overlay.remove());
  });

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

  it('asks first, then copies the selected year to the next year and reloads the schedules', async () => {
    const element = await loadSchedules([schedule]);
    fixture.componentInstance.yearFilter.set('2026-27');
    fixture.detectChanges();

    buttonByText(element, 'Clone to next year')!.click();
    http.expectNone('/api/FeeSchedules/clone');
    const question = await confirmQuestion(fixture, 'Clone to next year');
    expect(question).toContain('Main campus');
    expect(question).toContain('2026-27');
    expect(question).toContain('2027-28');

    const clone = await vi.waitFor(() => http.expectOne('/api/FeeSchedules/clone'));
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

  it('links to the page that sets a schedule on this campus and to the page that edits one', async () => {
    const element = await loadSchedules([schedule]);

    const add = Array.from(element.querySelectorAll('a')).find((link) => link.textContent?.trim() === 'Set a fee schedule');
    expect(add?.getAttribute('href')).toBe('/fees/schedules/new?campusId=campus-1');
    expect(element.querySelector('a[aria-label="Edit TUITION, Class1, 2026-27"]')?.getAttribute('href')).toBe('/fees/schedules/schedule-1/edit');
  });

  it('offers no add, edit or clone to a person who may only view', async () => {
    createPage([AccessRight.View]);
    const element = await loadSchedules([schedule]);

    expect(element.querySelectorAll('a')).toHaveLength(0);
    expect(buttonByText(element, 'Clone to next year')).toBeUndefined();
    expect(buttonByText(element, 'Breakdown')).toBeDefined();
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
