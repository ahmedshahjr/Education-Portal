import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL } from '../../web-api-client';
import { StudentTimetablePage } from './student-timetable.page';

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

function configure() {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
  });
}

describe('StudentTimetablePage', () => {
  it('shows the lessons of the student under their day, with the room', async () => {
    configure();
    const fixture = TestBed.createComponent(StudentTimetablePage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/StudentPortal/me/timetable').flush(
      blob([
        {
          id: '0190f3a0-0000-7000-8000-000000000011',
          courseId: '0190f3a0-0000-7000-8000-000000000012',
          courseName: 'Math',
          day: 'Monday',
          start: '09:00:00',
          end: '10:00:00',
          campusId: null,
          room: 'Room 4',
        },
      ])
    );

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(element.textContent).toContain('Math');
    });
    expect(element.textContent).toContain('Monday');
    expect(element.textContent).toContain('09:00');
    expect(element.textContent).toContain('Room 4');
  });

  it('shows the empty state when there are no lessons', async () => {
    configure();
    const fixture = TestBed.createComponent(StudentTimetablePage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/StudentPortal/me/timetable').flush(blob([]));

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(element.textContent).toContain('No lessons yet');
    });
  });
});
