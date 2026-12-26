import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL } from '../../web-api-client';
import { ClubJoinRequestsPage } from './club-join-requests.page';

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const REQUEST = '0190f3a0-0000-7000-8000-000000000040';
const pending = {
  id: REQUEST,
  clubId: '0190f3a0-0000-7000-8000-000000000041',
  clubName: 'Robotics',
  campusId: '0190f3a0-0000-7000-8000-000000000011',
  studentId: '0190f3a0-0000-7000-8000-000000000042',
  studentName: 'Ali Khan',
  requestedAt: '2026-12-20T08:00:00Z',
};

function render() {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
  });
  const fixture = TestBed.createComponent(ClubJoinRequestsPage);
  const http = TestBed.inject(HttpTestingController);
  fixture.detectChanges();
  return { fixture, http, element: fixture.nativeElement as HTMLElement };
}

/** Opens the page and answers its first list request with the given rows, then waits for the list to show. */
async function openWith(rows: unknown[], expectedText: string) {
  const page = render();
  page.http.expectOne((r) => r.url === '/api/Clubs/join-requests').flush(blob(rows));
  await vi.waitFor(() => {
    page.fixture.detectChanges();
    expect(page.element.textContent).toContain(expectedText);
  });
  return page;
}

/** Presses the button with this label, then answers the decision and the list request that follows it. */
function decide(page: ReturnType<typeof render>, label: string, decisionUrl: string) {
  [...page.element.querySelectorAll('button')].find((b) => b.textContent?.trim() === label)!.click();
  page.fixture.detectChanges();
  page.http.expectOne(decisionUrl).flush(null, { status: 204, statusText: 'No Content' });
  page.http.expectOne((r) => r.url === '/api/Clubs/join-requests').flush(blob([]));
}

describe('ClubJoinRequestsPage', () => {
  it('lists the pending requests with the student and the club', async () => {
    const { element } = await openWith([pending], 'Ali Khan');

    expect(element.textContent).toContain('Robotics');
  });

  it('approves a request and reads the list again', async () => {
    const page = await openWith([pending], 'Ali Khan');

    decide(page, 'Approve', `/api/Clubs/join-requests/${REQUEST}/approve`);

    await vi.waitFor(() => {
      page.fixture.detectChanges();
      expect(page.element.textContent).toContain('No pending requests');
    });
  });

  it('rejects a request without adding the student', async () => {
    const page = await openWith([pending], 'Ali Khan');

    decide(page, 'Reject', `/api/Clubs/join-requests/${REQUEST}/reject`);

    await vi.waitFor(() => {
      page.fixture.detectChanges();
      expect(page.element.textContent).toContain('No pending requests');
    });
    page.http.verify();
  });
});
