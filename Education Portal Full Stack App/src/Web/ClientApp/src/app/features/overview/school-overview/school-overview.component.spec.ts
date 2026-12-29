import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { API_BASE_URL } from '../../../web-api-client';
import { SchoolOverviewComponent } from './school-overview.component';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

describe('SchoolOverviewComponent (integration)', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [SchoolOverviewComponent],
      providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  function render(campuses: unknown[], trends: unknown) {
    const fixture = TestBed.createComponent(SchoolOverviewComponent);
    fixture.detectChanges();
    http.expectOne('/api/Overview/school').flush(json({ campuses }));
    http.expectOne('/api/Overview/school/trends').flush(json(trends));
    return fixture;
  }

  const titles = (el: HTMLElement) => [...el.querySelectorAll('h2')].map((h) => h.textContent?.trim());

  it('draws the counts the server sends and leaves out what the user may not see', async () => {
    const fixture = render([{ campusId: 'c1', campusName: 'Main Campus', students: 12, staff: null, enrolments: 0 }], {
      enrolments: null,
      attendance: [
        { month: '2026-11-01', value: null },
        { month: '2026-12-01', value: 95 },
      ],
    });
    const el = fixture.nativeElement as HTMLElement;

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(titles(el)).toEqual(['Students per campus', 'Active enrolments per campus', 'Attendance rate per month (%)']);
    });
    const values = [...el.querySelectorAll('.mm-bar-chart__value')].map((v) => v.textContent?.trim());
    expect(values).toEqual(['12', '0', '—', '95']);
  });

  it('says there is nothing to chart when every series is hidden', async () => {
    const fixture = render([], { enrolments: null, attendance: null });
    const el = fixture.nativeElement as HTMLElement;

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(el.textContent).toContain('There are no charts for your modules and campuses yet.');
    });
  });

  it('shows an error with a retry when a request fails', async () => {
    const fixture = TestBed.createComponent(SchoolOverviewComponent);
    fixture.detectChanges();
    http.expectOne('/api/Overview/school').flush(json({}), { status: 500, statusText: 'Server Error' });
    http.expectOne('/api/Overview/school/trends');
    const el = fixture.nativeElement as HTMLElement;

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(el.querySelector('[role="alert"]')).not.toBeNull();
      expect(el.querySelector('button')).not.toBeNull();
    });
  });
});
