import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL } from '../../../web-api-client';
import { HomeroomLeaveComponent } from './homeroom-leave.component';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const pending = {
  id: 'leave-1',
  studentId: 'stu-1',
  startDate: '2026-12-28',
  endDate: '2026-12-29',
  reason: 'Family wedding',
  status: 'Pending',
  decisionRemarks: undefined,
};

const setup = () => {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
  });
  const fixture = TestBed.createComponent(HomeroomLeaveComponent);
  return { fixture, http: TestBed.inject(HttpTestingController) };
};

describe('HomeroomLeaveComponent', () => {
  it('lists the leave requests of my homeroom students with approve and reject on the pending ones', async () => {
    const { fixture, http } = setup();
    fixture.detectChanges();
    http.expectOne('/api/StudentLeaveRequests/homeroom').flush(json([pending]));

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(fixture.nativeElement.textContent).toContain('Family wedding');
      expect(fixture.nativeElement.textContent).toContain('Approve');
      expect(fixture.nativeElement.textContent).toContain('Reject');
    });
    http.verify();
  });

  it('sends the approval for the chosen request and then reloads the list', async () => {
    const { fixture, http } = setup();
    fixture.detectChanges();
    http.expectOne('/api/StudentLeaveRequests/homeroom').flush(json([pending]));

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(fixture.nativeElement.querySelector('button')).not.toBeNull();
    });
    fixture.nativeElement.querySelector('input').value = ' Get well ';
    fixture.nativeElement.querySelector('button').click();

    await vi.waitFor(() => {
      const req = http.expectOne((r) => r.method === 'POST' && r.url === '/api/StudentLeaveRequests/leave-1/homeroom-decision');
      expect(JSON.parse(req.request.body as string)).toEqual(expect.objectContaining({ approve: true, remarks: 'Get well' }));
      req.flush(null, { status: 204, statusText: 'No Content' });
    });
    await vi.waitFor(() => http.expectOne('/api/StudentLeaveRequests/homeroom').flush(json([])));
    http.verify();
  });
});
