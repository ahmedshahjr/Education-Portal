import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL } from '../../web-api-client';
import { MyTeachingDayPage, todayAtUtcMidnight } from './my-teaching-day.page';

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

describe('MyTeachingDayPage', () => {
  it('asks for today as UTC midnight of the local calendar day', () => {
    const at = new Date(2027, 0, 4, 23, 30);

    expect(todayAtUtcMidnight(at).toISOString()).toBe('2027-01-04T00:00:00.000Z');
  });

  it('lists only the lessons the server returns for today, with their times and rooms', async () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
    });
    const fixture = TestBed.createComponent(MyTeachingDayPage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();

    http
      .expectOne((r) => r.url.startsWith('/api/TimetableSlots/mine') && r.method === 'GET')
      .flush(
        blob([
          { id: 'a', courseId: 'c', courseName: 'Math', day: 'Monday', start: '09:00:00', end: '10:00:00', room: 'Room 1' },
          { id: 'b', courseId: 'c', courseName: 'Math', day: 'Monday', start: '11:00:00', end: '12:00:00' },
        ]),
      );
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(fixture.nativeElement.textContent).toContain('Room 1');
    });

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('09:00–10:00');
    expect(text).toContain('11:00–12:00');
  });

  it('shows the empty state when the teacher has no lessons today', async () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
    });
    const fixture = TestBed.createComponent(MyTeachingDayPage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();

    http.expectOne((r) => r.url.startsWith('/api/TimetableSlots/mine')).flush(blob([]));
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(fixture.nativeElement.textContent).toContain('No lessons today');
    });
  });
});
