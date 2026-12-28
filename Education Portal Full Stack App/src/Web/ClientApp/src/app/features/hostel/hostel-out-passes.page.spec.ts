import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { API_BASE_URL, OutPassStatus } from '../../web-api-client';
import { HostelOutPassesPage } from './hostel-out-passes.page';

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const CAMPUS = '0190f3a0-0000-7000-8000-000000000003';
const PASS = '0190f3a0-0000-7000-8000-000000000040';

const pass = {
  id: PASS,
  studentName: 'Ali Khan',
  guardianName: 'Sara Khan',
  reason: 'Family wedding',
  status: OutPassStatus.Requested,
  outAt: '2026-12-26T08:00:00Z',
  expectedReturnAt: '2026-12-26T18:00:00Z',
  consentRecordedAt: null,
  returnedAt: null,
};

/** Renders the page for a school with one campus, so the campus is chosen at once, and answers the out-pass list. */
async function render(passes: unknown[] = [pass]) {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
  });
  const fixture = TestBed.createComponent(HostelOutPassesPage);
  const http = TestBed.inject(HttpTestingController);
  const element = fixture.nativeElement as HTMLElement;
  fixture.detectChanges();
  http.expectOne('/api/Campuses').flush(blob([{ id: CAMPUS, name: 'Main campus' }]));
  const passRequest = await vi.waitFor(() => http.expectOne((r) => r.url.startsWith('/api/Hostel/outpasses')));
  passRequest.flush(blob(passes));
  await vi.waitFor(() => {
    fixture.detectChanges();
    expect(fixture.componentInstance.loading()).toBe(false);
  });
  fixture.detectChanges();
  return { fixture, http, element };
}

afterEach(() => {
  document.querySelectorAll('.cdk-overlay-container').forEach((node) => node.replaceChildren());
});

describe('HostelOutPassesPage', () => {
  it('lists the out-passes of the campus with the boarder, guardian and state', async () => {
    const { element } = await render();

    const rows = [...element.querySelectorAll('table')[0].querySelectorAll('tbody tr')];
    expect(rows).toHaveLength(1);
    expect(rows[0].textContent).toContain('Ali Khan');
    expect(rows[0].textContent).toContain('Sara Khan');
    expect(rows[0].textContent).toContain('Family wedding');
    expect(rows[0].textContent).toContain('Requested');
  });

  it('hides the authorize and mark-back actions when the user has no Edit right', async () => {
    const { element } = await render();

    const buttons = [...element.querySelectorAll('button')].map((b) => b.textContent?.trim());
    expect(buttons).not.toContain('Authorize');
    expect(buttons).not.toContain('Mark back');
  });

  it('asks the server for the passes of one state when a status is picked', async () => {
    const { fixture, http } = await render();

    fixture.componentInstance.selectStatus(OutPassStatus.Authorized);
    const request = http.expectOne((r) => r.url.startsWith('/api/Hostel/outpasses'));
    const query = new URL(request.request.urlWithParams, 'http://localhost').searchParams;
    expect(query.get('campusId')).toBe(CAMPUS);
    expect(query.get('status')).toBe(OutPassStatus.Authorized);
    request.flush(blob([]));
  });

  it('shows the room and marks an overdue return', async () => {
    const { element } = await render([{ ...pass, status: OutPassStatus.Authorized, isOverdue: true, room: 'North 12' }]);

    const row = element.querySelector('tbody tr')!;
    expect(row.textContent).toContain('North 12');
    expect(row.textContent).toContain('Overdue return');
  });
});
