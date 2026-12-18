import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting, TestRequest } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { DashboardKpisComponent } from './dashboard-kpis.component';

/** The generated client reads the response as a Blob and parses the JSON text, so the test answers the same way. */
const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

describe('DashboardKpisComponent', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [DashboardKpisComponent],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('draws the cards the server sends, with the campus breakdown', async () => {
    const fixture = TestBed.createComponent(DashboardKpisComponent);
    fixture.detectChanges();

    const request: TestRequest = http.expectOne((r) => r.url.startsWith('/api/Dashboard/kpis'));
    request.flush(json({
      cards: [
        {
          key: 'active-students',
          module: 'Students',
          value: 12,
          byCampus: [{ campusId: 'c1', campusName: 'Main Campus', value: 12 }],
        },
      ],
    }));
    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.querySelector('.mm-kpi-label')?.textContent).toContain('Active students');
    });
    expect(element.querySelector('.mm-kpi-value')?.textContent).toContain('12');
    expect(element.querySelector('.mm-kpi-campuses')?.textContent).toContain('Main Campus');
  });

  it('shows the empty message when the user may see no card', async () => {
    const fixture = TestBed.createComponent(DashboardKpisComponent);
    fixture.detectChanges();

    http.expectOne((r) => r.url.startsWith('/api/Dashboard/kpis')).flush(json({ cards: [] }));
    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.querySelector('.mm-kpi-empty')).not.toBeNull();
    });
    expect(element.querySelector('.mm-kpi-grid')).toBeNull();
  });

  it('shows an alert instead of zeros when the request fails', async () => {
    const fixture = TestBed.createComponent(DashboardKpisComponent);
    fixture.detectChanges();

    http.expectOne((r) => r.url.startsWith('/api/Dashboard/kpis')).flush(new Blob(['boom']), { status: 500, statusText: 'Server Error' });
    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.querySelector('[role="alert"]')?.textContent).toContain('could not be loaded');
    });
    expect(element.querySelector('.mm-kpi-value')).toBeNull();
  });
});
