import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL } from '../../web-api-client';
import { MySelfServiceComponent } from './my-self-service.component';

/** A JSON body sent as a Blob, as the generated client expects for these calls. */
const body = (value: unknown) => new Blob([JSON.stringify(value)], { type: 'application/json' });

function render() {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([]), { provide: API_BASE_URL, useValue: '' }],
  });
  const fixture = TestBed.createComponent(MySelfServiceComponent);
  const http = TestBed.inject(HttpTestingController);
  fixture.detectChanges();
  return { fixture, http, element: fixture.nativeElement as HTMLElement };
}

describe('MySelfServiceComponent', () => {
  it('asks for the last 30 days of my own attendance and my own leave history', () => {
    const { http } = render();

    const attendance = http.expectOne((r) => r.url.startsWith('/api/StaffAttendance/my?'));
    expect(attendance.request.method).toBe('GET');
    const query = new URL(attendance.request.urlWithParams, 'http://localhost').searchParams;
    const from = new Date(query.get('from') ?? '');
    const to = new Date(query.get('to') ?? '');
    expect(Math.round((to.getTime() - from.getTime()) / 86_400_000)).toBe(30);
    attendance.flush(body([]));

    http.expectOne('/api/Leave/my-applications').flush(body([]));
  });

  it('lists my attendance days with their state and remarks', async () => {
    const { http, fixture, element } = render();

    http.expectOne((r) => r.url.startsWith('/api/StaffAttendance/my?')).flush(
      body([
        { date: '2026-12-22', status: 'Absent', remarks: 'Sick call' },
        { date: '2026-12-21', status: 'Present', remarks: null },
      ])
    );
    http.expectOne('/api/Leave/my-applications').flush(body([]));
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Sick call');
    });

    const rows = element.querySelectorAll('table')[0].querySelectorAll('tbody tr');
    expect(rows.length).toBe(2);
    expect(rows[0].textContent).toContain('Absent');
    expect(rows[1].textContent).toContain('Present');
  });

  it('says so when there is no attendance in the last 30 days', async () => {
    const { http, fixture, element } = render();

    http.expectOne((r) => r.url.startsWith('/api/StaffAttendance/my?')).flush(body([]));
    http.expectOne('/api/Leave/my-applications').flush(body([]));
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('No attendance is recorded for you in the last 30 days.');
    });
  });

  it('lists my leave applications with the type, dates, days and state', async () => {
    const { http, fixture, element } = render();

    http.expectOne((r) => r.url.startsWith('/api/StaffAttendance/my?')).flush(body([]));
    http.expectOne('/api/Leave/my-applications').flush(
      body([
        { id: 'leave-1', staffId: 'staff', staffName: 'Hina Khan', campusId: 'campus', type: 'Sick', startDate: '2026-12-30', endDate: '2026-12-31', billableDays: 2, reason: 'Fever.', status: 'Approved', decisionRemarks: null },
      ])
    );
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Approved');
    });

    const row = element.querySelector('table[aria-describedby="my-leave-caption"] tbody tr');
    expect(row?.textContent).toContain('Sick');
    expect(row?.textContent).toContain('2');
  });

  it('says so when I have no leave applications', async () => {
    const { http, fixture, element } = render();

    http.expectOne((r) => r.url.startsWith('/api/StaffAttendance/my?')).flush(body([]));
    http.expectOne('/api/Leave/my-applications').flush(body([]));
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('You have no leave applications.');
    });
  });

  it('links to my payslips, the existing payslip screen', () => {
    const { http, element } = render();
    http.expectOne((r) => r.url.startsWith('/api/StaffAttendance/my?')).flush(body([]));
    http.expectOne('/api/Leave/my-applications').flush(body([]));

    const link = element.querySelector('a[href="/my-payslips"]');
    expect(link?.textContent).toContain('View my payslips');
  });
});
