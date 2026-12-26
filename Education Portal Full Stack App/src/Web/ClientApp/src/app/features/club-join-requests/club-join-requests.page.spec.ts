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

describe('ClubJoinRequestsPage', () => {
  it('lists the pending requests with the student and the club', async () => {
    const { fixture, http, element } = render();
    http.expectOne((r) => r.url === '/api/Clubs/join-requests').flush(blob([pending]));

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Ali Khan');
    });
    expect(element.textContent).toContain('Robotics');
  });

  it('approves a request and reads the list again', async () => {
    const { fixture, http, element } = render();
    http.expectOne((r) => r.url === '/api/Clubs/join-requests').flush(blob([pending]));
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Ali Khan');
    });

    [...element.querySelectorAll('button')].find((b) => b.textContent?.trim() === 'Approve')!.click();
    fixture.detectChanges();
    http.expectOne(`/api/Clubs/join-requests/${REQUEST}/approve`).flush(null, { status: 204, statusText: 'No Content' });
    http.expectOne((r) => r.url === '/api/Clubs/join-requests').flush(blob([]));

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('No pending requests');
    });
  });

  it('rejects a request without adding the student', async () => {
    const { fixture, http, element } = render();
    http.expectOne((r) => r.url === '/api/Clubs/join-requests').flush(blob([pending]));
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Ali Khan');
    });

    [...element.querySelectorAll('button')].find((b) => b.textContent?.trim() === 'Reject')!.click();
    fixture.detectChanges();
    http.expectOne(`/api/Clubs/join-requests/${REQUEST}/reject`).flush(null, { status: 204, statusText: 'No Content' });
    http.expectOne((r) => r.url === '/api/Clubs/join-requests').flush(blob([]));

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('No pending requests');
    });
    http.verify();
  });
});
