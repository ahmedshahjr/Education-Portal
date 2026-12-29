import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL } from '../../web-api-client';
import { MySelfServiceComponent } from './my-self-service.component';

/** A JSON body sent as a Blob, as the generated client expects for these calls. */
const body = (value: unknown) => new Blob([JSON.stringify(value)], { type: 'application/json' });

const ATTENDANCE_URL = (r: { url: string }) => r.url.startsWith('/api/StaffAttendance/my?');
const LEAVE_URL = '/api/Leave/my-applications';
const SUBMIT_URL = '/api/Leave/my-applications';

function render() {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([]), { provide: API_BASE_URL, useValue: '' }],
  });
  const fixture = TestBed.createComponent(MySelfServiceComponent);
  const http = TestBed.inject(HttpTestingController);
  fixture.detectChanges();
  return { fixture, http, element: fixture.nativeElement as HTMLElement };
}

/** Answers both requests the card makes on load, then waits for the text to show. */
async function answer(
  fixture: ComponentFixture<MySelfServiceComponent>,
  http: HttpTestingController,
  attendance: unknown[],
  leave: unknown[],
  expectedText: string,
  element: HTMLElement
) {
  http.expectOne(ATTENDANCE_URL).flush(body(attendance));
  http.expectOne(LEAVE_URL).flush(body(leave));
  await vi.waitFor(() => {
    fixture.detectChanges();
    expect(element.textContent).toContain(expectedText);
  });
}

describe('MySelfServiceComponent', () => {
  it('asks for the last 30 days of my own attendance and my own leave history', () => {
    const { http } = render();

    const attendance = http.expectOne(ATTENDANCE_URL);
    expect(attendance.request.method).toBe('GET');
    const query = new URL(attendance.request.urlWithParams, 'http://localhost').searchParams;
    const from = new Date(query.get('from') ?? '');
    const to = new Date(query.get('to') ?? '');
    expect(Math.round((to.getTime() - from.getTime()) / 86_400_000)).toBe(30);
    attendance.flush(body([]));

    http.expectOne(LEAVE_URL).flush(body([]));
  });

  it('lists my attendance days with their state and remarks', async () => {
    const { http, fixture, element } = render();

    await answer(
      fixture,
      http,
      [
        { date: '2026-12-22', status: 'Absent', remarks: 'Sick call' },
        { date: '2026-12-21', status: 'Present', remarks: null },
      ],
      [],
      'Sick call',
      element
    );

    const rows = element.querySelectorAll('table')[0].querySelectorAll('tbody tr');
    expect(rows.length).toBe(2);
    expect(rows[0].textContent).toContain('Absent');
    expect(rows[1].textContent).toContain('Present');
  });

  it('says so when there is no attendance in the last 30 days', async () => {
    const { http, fixture, element } = render();

    await answer(fixture, http, [], [], 'No attendance is recorded for you in the last 30 days.', element);
  });

  it('lists my leave applications with the type, dates, days and state', async () => {
    const { http, fixture, element } = render();

    await answer(
      fixture,
      http,
      [],
      [
        { id: 'leave-1', staffId: 'staff', staffName: 'Hina Khan', campusId: 'campus', type: 'Sick', startDate: '2026-12-30', endDate: '2026-12-31', billableDays: 2, reason: 'Fever.', status: 'Approved', decisionRemarks: null },
      ],
      'Approved',
      element
    );

    const row = element.querySelector('table[aria-describedby="my-leave-caption"] tbody tr');
    expect(row?.textContent).toContain('Sick');
    expect(row?.textContent).toContain('2');
  });

  it('says so when I have no leave applications', async () => {
    const { http, fixture, element } = render();

    await answer(fixture, http, [], [], 'You have no leave applications.', element);
  });

  it('links to my payslips, the existing payslip screen', () => {
    const { http, element } = render();
    http.expectOne(ATTENDANCE_URL).flush(body([]));
    http.expectOne(LEAVE_URL).flush(body([]));

    const link = element.querySelector('a[href="/my-payslips"]');
    expect(link?.textContent).toContain('View my payslips');
  });

  it('refuses a leave request whose last day is before the first day, and sends nothing', async () => {
    const { http, fixture, element } = render();
    await answer(fixture, http, [], [], 'You have no leave applications.', element);

    fillRequest(element, '1/12/2027', '1/10/2027', 'Family matter.');
    submitRequest(element);
    fixture.detectChanges();

    expect(element.querySelector('.my-self__request [role="alert"]')?.textContent).toContain('The last day cannot be before the first day.');
    http.expectNone((r) => r.method === 'POST' && r.url === SUBMIT_URL);
  });

  it('sends my leave request and shows it in my history again', async () => {
    const { http, fixture, element } = render();
    await answer(fixture, http, [], [], 'You have no leave applications.', element);

    fillRequest(element, '1/10/2027', '1/11/2027', 'Family matter.');
    submitRequest(element);
    const sent = http.expectOne((r) => r.method === 'POST' && r.url === SUBMIT_URL);
    const payload = JSON.parse(sent.request.body as string);
    expect(payload.reason).toBe('Family matter.');
    expect(String(payload.startDate).slice(0, 10)).toBe('2027-01-10');
    sent.flush(body('leave-2'));

    // The generated client reads the response blob asynchronously, so the reload comes a moment later.
    const reload = await vi.waitFor(() => http.expectOne(LEAVE_URL));
    reload.flush(body([
      { id: 'leave-2', staffId: 'staff', staffName: 'Hina Khan', campusId: 'campus', type: 'Annual', startDate: '2027-01-10', endDate: '2027-01-11', billableDays: 2, reason: 'Family matter.', status: 'Pending', decisionRemarks: null },
    ]));
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.querySelector('table[aria-describedby="my-leave-caption"]')?.textContent).toContain('Pending');
    });
  });
});

/** Types the request form's dates and reason, the way the teacher does. */
function fillRequest(element: HTMLElement, start: string, end: string, reason: string) {
  const set = (id: string, value: string) => {
    const field = element.querySelector<HTMLInputElement | HTMLTextAreaElement>(`#${id}`);
    if (!field) throw new Error(`missing ${id}`);
    field.value = value;
    field.dispatchEvent(new Event('input'));
    // A date picker reports the typed date on change, as when the teacher leaves the field.
    field.dispatchEvent(new Event('change'));
  };
  set('my-request-start', start);
  set('my-request-end', end);
  set('my-request-reason', reason);
}

function submitRequest(element: HTMLElement) {
  element.querySelector<HTMLFormElement>('form.my-self__request')?.dispatchEvent(new Event('submit'));
}
