import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting, TestRequest } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { DashboardKpisComponent } from './dashboard-kpis.component';
import { csvCell, kpiCardsToCsv } from './kpi-csv';

/** The generated client reads the response as a Blob and parses the JSON text, so the test answers the same way. */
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
    http.expectOne((r) => r.url.startsWith('/api/Campuses')).flush(json(campuses));
  }

  it('draws the cards the server sends, with the campus breakdown and a link to the screen', async () => {
    const fixture = TestBed.createComponent(DashboardKpisComponent);
    fixture.detectChanges();

    const request: TestRequest = http.expectOne((r) => r.url.startsWith('/api/Dashboard/kpis'));
    request.flush(json({ cards: [studentsCard, staffCard] }));
    answerCampuses();

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.querySelector('.mm-kpi-label')?.textContent).toContain('Active students');
    });
    expect(element.querySelector('.mm-kpi-value')?.textContent).toContain('12');
    expect(element.querySelector('.mm-kpi-campuses')?.textContent).toContain('Main Campus');
    expect(element.querySelectorAll('.mm-kpi-card')).toHaveLength(2);
    expect(element.querySelector('a.mm-kpi-open')?.getAttribute('href')).toBe('/students');
  });

  it('asks the server again for one campus when the campus filter changes', async () => {
    const fixture = TestBed.createComponent(DashboardKpisComponent);
    fixture.detectChanges();
    http.expectOne((r) => r.url.startsWith('/api/Dashboard/kpis')).flush(json({ cards: [studentsCard] }));
    answerCampuses([{ id: 'c1', name: 'Main Campus' }, { id: 'c2', name: 'North Campus' }]);

    fixture.componentInstance['choose']('c2');

    const again = http.expectOne((r) => r.url.startsWith('/api/Dashboard/kpis'));
    expect(again.request.url).toContain('campusId=c2');
    again.flush(json({ cards: [studentsCard] }));
  });

  it('shows the empty message when the user may see no card', async () => {
    const fixture = TestBed.createComponent(DashboardKpisComponent);
    fixture.detectChanges();

    http.expectOne((r) => r.url.startsWith('/api/Dashboard/kpis')).flush(json({ cards: [] }));
    answerCampuses();
    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.querySelector('.mm-kpi-empty')).not.toBeNull();
    });
    expect(element.querySelector('.mm-kpi-grid')).toBeNull();
    expect(element.querySelector('.mm-kpi-toolbar button')).toBeNull();
  });

  it('shows an alert instead of zeros when the request fails', async () => {
    const fixture = TestBed.createComponent(DashboardKpisComponent);
    fixture.detectChanges();

    http.expectOne((r) => r.url.startsWith('/api/Dashboard/kpis')).flush(json({}), { status: 500, statusText: 'Server Error' });
    answerCampuses();
    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.querySelector('[role="alert"]')).not.toBeNull();
    });
    expect(element.querySelector('.mm-kpi-value')).toBeNull();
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

  it('neutralises spreadsheet formulas and quotes cells that need it', () => {
    expect(csvCell('=HYPERLINK("x")')).toBe(`"'=HYPERLINK(""x"")"`);
    expect(csvCell('+1')).toBe("'+1");
    expect(csvCell('Gulberg, Lahore')).toBe('"Gulberg, Lahore"');
    expect(csvCell(42)).toBe('42');
  });
});
