import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting, TestRequest } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import type { DashboardViewName } from './dashboard-kpis.api';
import { RightsService } from '../../../core/rights/rights.service';
import { DashboardKpisComponent } from './dashboard-kpis.component';
import { csvCell, kpiCardsToCsv } from './kpi-csv';

/** The generated campus client reads the response as a Blob and parses the JSON text, so the test answers the same way. */
const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const studentsCard = {
  key: 'active-students',
  module: 'Students',
  value: 12,
  byCampus: [{ campusId: 'c1', campusName: 'Main Campus', value: 12 }],
};

const staffCard = {
  key: 'active-staff',
  module: 'Staff',
  value: 3,
  byCampus: [{ campusId: 'c1', campusName: 'Main Campus', value: 3 }],
};

const feesCard = {
  key: 'fees-collected',
  module: 'Fees',
  totals: [{ currencyCode: 'AED', amount: 650 }],
};

describe('DashboardKpisComponent', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [DashboardKpisComponent],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  /** Answers the campus list the filter loads with one campus, so the page is not held open by it. */
  function answerCampuses(campuses: unknown[] = []) {
    http.expectOne((r) => r.url.startsWith('/api/AcademicYears')).flush(json([]));
    http.expectOne((r) => r.url.startsWith('/api/Campuses')).flush(json(campuses));
  }

  it('draws the cards the server sends, with the campus breakdown and a link to the screen', async () => {
    const fixture = TestBed.createComponent(DashboardKpisComponent);
    fixture.detectChanges();

    const request: TestRequest = http.expectOne((r) => r.url.startsWith('/api/Dashboard/kpis'));
    request.flush({ cards: [studentsCard, staffCard], moneyCards: [] });
    answerCampuses();

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.querySelector('.mm-stat-card__label, .mm-kpi-label')?.textContent).toContain('Active students');
    });
    expect(element.querySelector('.mm-stat-card__value, .mm-kpi-value')?.textContent).toContain('12');
    expect(element.querySelector('.mm-kpi-campuses')?.textContent).toContain('Main Campus');
    expect(element.querySelectorAll('.mm-kpi-card')).toHaveLength(2);
    expect(element.querySelector('a.mm-stat-card--link')?.getAttribute('href')).toBe('/students');
  });

  it('draws the fees card in its currency and links it to the receipts screen', async () => {
    const fixture = TestBed.createComponent(DashboardKpisComponent);
    fixture.detectChanges();
    http.expectOne((r) => r.url.startsWith('/api/Dashboard/kpis')).flush({ cards: [], moneyCards: [feesCard] });
    answerCampuses();

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.querySelector('.mm-stat-card__label, .mm-kpi-label')?.textContent).toContain('Fees collected');
    });
    expect(element.querySelector('.mm-stat-card__value, .mm-kpi-value')?.textContent).toContain('AED');
    expect(element.querySelector('.mm-stat-card__value, .mm-kpi-value')?.textContent).toContain('650');
    expect(element.querySelector('a.mm-stat-card--link')?.getAttribute('href')).toBe('/fees/receipts');
  });

  it('asks the server again for one campus when the campus filter changes', async () => {
    const fixture = TestBed.createComponent(DashboardKpisComponent);
    fixture.detectChanges();
    http.expectOne((r) => r.url.startsWith('/api/Dashboard/kpis')).flush({ cards: [studentsCard], moneyCards: [] });
    answerCampuses([{ id: 'c1', name: 'Main Campus' }, { id: 'c2', name: 'North Campus' }]);

    fixture.componentInstance['choose']('c2');

    const again = http.expectOne((r) => r.url.startsWith('/api/Dashboard/kpis'));
    expect(again.request.params.get('campusId')).toBe('c2');
    again.flush({ cards: [studentsCard], moneyCards: [] });
  });

  it('keeps the chosen campus on each drill-down link', async () => {
    const fixture = TestBed.createComponent(DashboardKpisComponent);
    fixture.detectChanges();
    http.expectOne((r) => r.url.startsWith('/api/Dashboard/kpis')).flush({ cards: [studentsCard], moneyCards: [] });
    answerCampuses([{ id: 'c1', name: 'Main Campus' }, { id: 'c2', name: 'North Campus' }]);

    fixture.componentInstance['choose']('c2');
    http.expectOne((r) => r.url.startsWith('/api/Dashboard/kpis')).flush({ cards: [studentsCard], moneyCards: [] });
    fixture.detectChanges();

    const link = (fixture.nativeElement as HTMLElement).querySelector('a.mm-stat-card--link');
    expect(link?.getAttribute('href')).toBe('/students?campusId=c2');
  });

  it('sends the period as calendar dates, and does not send a period that ends before it starts', async () => {
    const fixture = TestBed.createComponent(DashboardKpisComponent);
    fixture.detectChanges();
    http.expectOne((r) => r.url.startsWith('/api/Dashboard/kpis')).flush({ cards: [], moneyCards: [] });
    answerCampuses();

    const component = fixture.componentInstance;
    component['choosePeriod'](new Date(2026, 3, 1), new Date(2026, 3, 30));
    const sent = http.expectOne((r) => r.url.startsWith('/api/Dashboard/kpis'));
    expect(sent.request.params.get('fromDate')).toBe('2026-04-01');
    expect(sent.request.params.get('toDate')).toBe('2026-04-30');
    sent.flush({ cards: [], moneyCards: [] });

    component['choosePeriod'](new Date(2026, 4, 10), new Date(2026, 4, 1));
    expect(component['periodValid']()).toBe(false);
    http.expectNone((r) => r.url.startsWith('/api/Dashboard/kpis'));
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).querySelector('[role="alert"]')).not.toBeNull();
  });

  /** Opens a card set, answers the server with one card, and returns the label and drill-down the card shows. */
  const showOneCard = (
    view: DashboardViewName,
    card: { key: string; module: string; value?: number; byCampus?: unknown[]; totals?: unknown[] },
    isMoney: boolean,
  ): { label: string; drill: string | null } => {
    const fixture = TestBed.createComponent(DashboardKpisComponent);
    fixture.detectChanges();
    http.expectOne((r) => r.url.startsWith('/api/Dashboard/kpis')).flush({ cards: [], moneyCards: [] });
    answerCampuses();

    fixture.componentInstance['chooseView'](view);
    http.expectOne((r) => r.url.startsWith('/api/Dashboard/kpis')).flush(
      isMoney ? { cards: [], moneyCards: [card] } : { cards: [card], moneyCards: [] },
    );
    fixture.detectChanges();

    const label = (fixture.nativeElement as HTMLElement).querySelector('.mm-stat-card__label, .mm-kpi-label')?.textContent ?? '';
    return { label, drill: fixture.componentInstance['drillDown'](card) };
  };

  it('sets the period to the chosen academic year and asks the server for that period', async () => {
    const fixture = TestBed.createComponent(DashboardKpisComponent);
    fixture.detectChanges();
    http.expectOne((r) => r.url.startsWith('/api/Dashboard/kpis')).flush({ cards: [], moneyCards: [] });
    http.expectOne((r) => r.url.startsWith('/api/Campuses')).flush(json([]));
    http.expectOne((r) => r.url.startsWith('/api/AcademicYears')).flush(
      json([{ id: 'y1', name: '2026-27', startDate: '2026-04-01', endDate: '2027-03-31', isCurrent: true, status: 'Active', terms: [] }]),
    );

    await vi.waitFor(() => expect(fixture.componentInstance['years']()).toHaveLength(1));
    fixture.componentInstance['chooseYear']('y1');

    const sent = http.expectOne((r) => r.url.startsWith('/api/Dashboard/kpis'));
    expect(sent.request.params.get('fromDate')).toBe('2026-04-01');
    expect(sent.request.params.get('toDate')).toBe('2027-03-31');
    sent.flush({ cards: [], moneyCards: [] });
  });

  it('shows the three money and attendance cards with their labels and drill-downs', () => {
    const overdue = showOneCard(
      'Accountant',
      { key: 'fees-overdue', module: 'Fees', totals: [{ currencyCode: 'AED', amount: 1000 }] },
      true,
    );
    expect(overdue).toEqual({ label: 'Fees over 60 days overdue', drill: '/fees/aging' });

    const billed = showOneCard(
      'Accountant',
      { key: 'fees-billed', module: 'Fees', totals: [{ currencyCode: 'AED', amount: 1000 }] },
      true,
    );
    expect(billed).toEqual({ label: 'Fees billed', drill: '/fees/invoices' });

    const cash = showOneCard(
      'Accountant',
      { key: 'cash-bank-position', module: 'Accounting', totals: [{ currencyCode: 'AED', amount: 700 }] },
      true,
    );
    expect(cash).toEqual({ label: 'Cash and bank position', drill: '/bank-reconciliation' });

    const profit = showOneCard(
      'Accountant',
      { key: 'profit-and-loss', module: 'Accounting', totals: [{ currencyCode: 'AED', amount: 300 }] },
      true,
    );
    expect(profit).toEqual({ label: 'Profit for the period', drill: '/financial-reports' });

    const attendance = showOneCard('Principal', { key: 'attendance-rate', module: 'Attendance', value: 67, byCampus: [] }, false);
    expect(attendance).toEqual({ label: 'Attendance today (%)', drill: '/attendance' });

    const staffAttendance = showOneCard('HrManager', { key: 'staff-attendance-rate', module: 'HrPayroll', value: 90, byCampus: [] }, false);
    expect(staffAttendance).toEqual({ label: 'Staff attendance today (%)', drill: '/staff-attendance' });
  });

  it('asks the server for the chosen card set and shows only that set', async () => {
    const fixture = TestBed.createComponent(DashboardKpisComponent);
    fixture.detectChanges();
    http.expectOne((r) => r.url.startsWith('/api/Dashboard/kpis')).flush({ cards: [studentsCard, staffCard], moneyCards: [] });
    answerCampuses();

    fixture.componentInstance['chooseView']('Accountant');

    const sent = http.expectOne((r) => r.url.startsWith('/api/Dashboard/kpis'));
    expect(sent.request.params.get('view')).toBe('Accountant');
    sent.flush({ cards: [], moneyCards: [feesCard] });
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).querySelector('.mm-stat-card__label, .mm-kpi-label')?.textContent).toContain('Fees collected');
  });

  /** Opens one card set, answers the server with its cards, and returns the labels shown on screen. */
  const showCardSet = (view: DashboardViewName, cards: unknown[]): string[] => {
    const fixture = TestBed.createComponent(DashboardKpisComponent);
    fixture.detectChanges();
    http.expectOne((r) => r.url.startsWith('/api/Dashboard/kpis')).flush({ cards: [studentsCard, staffCard], moneyCards: [] });
    answerCampuses();

    fixture.componentInstance['chooseView'](view);

    const sent = http.expectOne((r) => r.url.startsWith('/api/Dashboard/kpis'));
    expect(sent.request.params.get('view')).toBe(view);
    sent.flush({ cards, moneyCards: [] });
    fixture.detectChanges();
    return Array.from((fixture.nativeElement as HTMLElement).querySelectorAll('.mm-stat-card__label, .mm-kpi-label')).map((el) => el.textContent ?? '');
  };

  it('asks the server for the HR manager card set and shows the pending leave requests', () => {
    const labels = showCardSet('HrManager', [
      { key: 'active-staff', module: 'Staff', value: 12, byCampus: [] },
      { key: 'teaching-staff', module: 'Staff', value: 8, byCampus: [] },
      { key: 'non-teaching-staff', module: 'Staff', value: 4, byCampus: [] },
      { key: 'pending-leaves', module: 'HrPayroll', value: 3, byCampus: [] },
    ]);
    expect(labels.some((text) => text.includes('Teaching staff'))).toBe(true);
    expect(labels.some((text) => text.includes('Non-teaching staff'))).toBe(true);
    expect(labels.some((text) => text.includes('Leave requests waiting'))).toBe(true);
  });

  it('asks the server for the principal card set and shows the approvals queue', () => {
    const labels = showCardSet('Principal', [
      { key: 'active-students', module: 'Students', value: 120, byCampus: [] },
      { key: 'pending-mark-sheets', module: 'Exams', value: 2, byCampus: [] },
      { key: 'pending-concessions', module: 'Fees', value: 1, byCampus: [] },
    ]);
    expect(labels.some((text) => text.includes('Mark sheets to approve'))).toBe(true);
    expect(labels.some((text) => text.includes('Fee concessions to decide'))).toBe(true);
  });

  it('asks the server for the academic coordinator card set and shows the enrolments and absences', () => {
    const labels = showCardSet('AcademicCoordinator', [
      { key: 'active-enrolments', module: 'AcademicSetup', value: 40, byCampus: [] },
      { key: 'todays-absences', module: 'Attendance', value: 4, byCampus: [] },
    ]);
    expect(labels.some((text) => text.includes('Active enrolments'))).toBe(true);
    expect(labels.some((text) => text.includes('Absences today'))).toBe(true);
  });

  it('asks the server for the admissions card set and shows the open enquiries', () => {
    const labels = showCardSet('Admissions', [{ key: 'open-enquiries', module: 'Admissions', value: 5, byCampus: [] }]);
    expect(labels.some((text) => text.includes('Open enquiries'))).toBe(true);
  });

  it('shows the empty message when the user may see no card', async () => {
    const fixture = TestBed.createComponent(DashboardKpisComponent);
    fixture.detectChanges();

    http.expectOne((r) => r.url.startsWith('/api/Dashboard/kpis')).flush({ cards: [], moneyCards: [] });
    answerCampuses();
    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.querySelector('.mm-kpi-empty')).not.toBeNull();
    });
    expect(element.querySelector('.mm-kpi-grid')).toBeNull();
    expect([...element.querySelectorAll('.mm-kpi-toolbar button')].some((b) => b.textContent?.includes('Export CSV'))).toBe(false);
  });

  it('shows skeleton cards while loading instead of a blank area', () => {
    const fixture = TestBed.createComponent(DashboardKpisComponent);
    fixture.detectChanges();

    const element = fixture.nativeElement as HTMLElement;
    expect(element.querySelectorAll('.mm-kpi-skeleton-card')).toHaveLength(4);

    http.expectOne((r) => r.url.startsWith('/api/Dashboard/kpis')).flush({ cards: [], moneyCards: [] });
    answerCampuses();
  });

  it('degrades a 403 response to the plain empty note without an error alert', async () => {
    const fixture = TestBed.createComponent(DashboardKpisComponent);
    fixture.detectChanges();

    http.expectOne((r) => r.url.startsWith('/api/Dashboard/kpis')).flush({}, { status: 403, statusText: 'Forbidden' });
    answerCampuses();
    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.querySelector('.mm-kpi-empty')).not.toBeNull();
    });
    expect(element.querySelector('[role="alert"]')).toBeNull();
  });

  it('retries loading KPIs when the Retry button is clicked after a failure', async () => {
    const fixture = TestBed.createComponent(DashboardKpisComponent);
    fixture.detectChanges();

    http.expectOne((r) => r.url.startsWith('/api/Dashboard/kpis')).flush({}, { status: 500, statusText: 'Server Error' });
    answerCampuses();
    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.querySelector('.mm-kpi-retry')).not.toBeNull();
    });

    element.querySelector<HTMLButtonElement>('.mm-kpi-retry')!.click();
    http.expectOne((r) => r.url.startsWith('/api/Dashboard/kpis')).flush({ cards: [studentsCard], moneyCards: [] });
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.querySelector('.mm-stat-card__label, .mm-kpi-label')?.textContent).toContain('Active students');
    });
  });

  it('shows an alert instead of zeros when the request fails', async () => {
    const fixture = TestBed.createComponent(DashboardKpisComponent);
    fixture.detectChanges();

    http.expectOne((r) => r.url.startsWith('/api/Dashboard/kpis')).flush({}, { status: 500, statusText: 'Server Error' });
    answerCampuses();
    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.querySelector('[role="alert"]')).not.toBeNull();
    });
    expect(element.querySelector('.mm-stat-card__value, .mm-kpi-value')).toBeNull();
  });

  /** Renders one card and returns the Export CSV button. */
  async function renderWithExport() {
    const fixture = TestBed.createComponent(DashboardKpisComponent);
    fixture.detectChanges();
    http.expectOne((r) => r.url.startsWith('/api/Dashboard/kpis')).flush({ cards: [studentsCard], moneyCards: [] });
    answerCampuses();
    const element = fixture.nativeElement as HTMLElement;
    const exportButton = () => [...element.querySelectorAll<HTMLButtonElement>('.mm-kpi-toolbar button')].find((b) => b.textContent?.includes('Export CSV'));
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(exportButton()).toBeDefined();
    });
    return { fixture, element, button: exportButton()! };
  }

  it('records the export before it writes the file', async () => {
    const createUrl = vi.fn(() => 'blob:kpis');
    URL.createObjectURL = createUrl;
    URL.revokeObjectURL = vi.fn();
    const { button } = await renderWithExport();

    button.click();

    const record = http.expectOne('/api/Dashboard/exports');
    expect(record.request.method).toBe('POST');
    expect(record.request.body).toMatchObject({ format: 'Csv', view: 'All' });
    expect(createUrl).not.toHaveBeenCalled();
    record.flush(null);
    expect(createUrl).toHaveBeenCalledOnce();
  });

  it('writes no file and says so when the export cannot be recorded', async () => {
    const createUrl = vi.fn(() => 'blob:kpis');
    URL.createObjectURL = createUrl;
    const { fixture, element, button } = await renderWithExport();

    button.click();
    http.expectOne('/api/Dashboard/exports').flush(null, { status: 500, statusText: 'Server Error' });
    fixture.detectChanges();

    expect(createUrl).not.toHaveBeenCalled();
    expect(element.querySelector('[role="alert"]')?.textContent).toContain('The export could not be made');
  });

  it('caps headline row at 4 KPIs and groups remaining cards into domain pill tabs', async () => {
    const fixture = TestBed.createComponent(DashboardKpisComponent);
    fixture.detectChanges();
    http.expectOne((r) => r.url.startsWith('/api/Dashboard/kpis')).flush({
      cards: [
        studentsCard,
        staffCard,
        { key: 'attendance-rate', module: 'Attendance', value: 94, byCampus: [] },
        { key: 'fee-collection-rate', module: 'Fees', value: 82, byCampus: [] },
        { key: 'open-enquiries', module: 'Admissions', value: 7, byCampus: [] },
        { key: 'pending-leaves', module: 'HrPayroll', value: 2, byCampus: [] },
      ],
      moneyCards: [feesCard],
    });
    answerCampuses();

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.querySelectorAll('.mm-kpi-card--headline')).toHaveLength(4);
    });
    expect(element.querySelector('.mm-kpi-tabs')).not.toBeNull();
    expect(element.querySelectorAll('.mm-kpi-card--headline a.mm-stat-card--link')).toHaveLength(4);
    expect(element.querySelectorAll('.mm-kpi-card--headline .mm-stat-card__arrow')).toHaveLength(4);
  });

  it('renders non-permitted cards as static tiles with no link and no corner arrow', async () => {
    const rights = TestBed.inject(RightsService);
    vi.spyOn(rights, 'loaded').mockReturnValue(true);
    vi.spyOn(rights, 'can').mockImplementation((module) => module === 'Students');

    const fixture = TestBed.createComponent(DashboardKpisComponent);
    fixture.detectChanges();
    http.expectOne((r) => r.url.startsWith('/api/Dashboard/kpis')).flush({
      cards: [studentsCard, staffCard],
      moneyCards: [],
    });
    answerCampuses();

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.querySelectorAll('.mm-kpi-card')).toHaveLength(2);
    });
    expect(element.querySelectorAll('a.mm-stat-card--link')).toHaveLength(1);
    expect(element.querySelectorAll('.mm-stat-card__arrow')).toHaveLength(1);
    expect(element.querySelectorAll('div.mm-stat-card')).toHaveLength(1);
  });
});

describe('KPI CSV export', () => {
  it('writes one row per card total and per campus, with the label of each card', () => {
    const csv = kpiCardsToCsv(
      [{ key: 'active-students', module: 'Students', value: 5, byCampus: [{ campusId: 'c1', campusName: 'Main', value: 5 }] }] as never,
      () => 'Active students',
      'All campuses',
    );
    expect(csv.split('\r\n')).toEqual([
      'Card,Campus,Value',
      'Active students,All campuses,5',
      'Active students,Main,5',
    ]);
  });

  it('writes each money total with its currency code, never summed across currencies', () => {
    const csv = kpiCardsToCsv(
      [],
      () => 'Fees collected',
      'All campuses',
      [{ key: 'fees-collected', module: 'Fees', totals: [{ currencyCode: 'AED', amount: 650 }] }] as never,
    );
    expect(csv.split('\r\n')).toEqual(['Card,Campus,Value', 'Fees collected,All campuses,AED 650.00']);
  });

  it('neutralises spreadsheet formulas and quotes cells that need it', () => {
    expect(csvCell('=HYPERLINK("x")')).toBe(`"'=HYPERLINK(""x"")"`);
    expect(csvCell('+1')).toBe("'+1");
    expect(csvCell('Gulberg, Lahore')).toBe('"Gulberg, Lahore"');
    expect(csvCell(42)).toBe('42');
  });
});
