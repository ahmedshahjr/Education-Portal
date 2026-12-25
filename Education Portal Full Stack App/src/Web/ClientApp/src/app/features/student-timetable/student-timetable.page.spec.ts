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
  it('shows today lessons with their times and room', async () => {
    configure();
    const fixture = TestBed.createComponent(StudentTimetablePage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/StudentPortal/my-day').flush(
      blob([
        {
          id: '0190f3a0-0000-7000-8000-000000000011',
          courseId: '0190f3a0-0000-7000-8000-000000000012',
          courseName: 'Math',
          teacherName: 'Sara Ali',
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
    expect(element.textContent).toContain('09:00');
    expect(element.textContent).toContain('Room 4');
    expect(element.textContent).toContain('Sara Ali');
  });

  it('shows the empty state when there are no lessons', async () => {
    configure();
    const fixture = TestBed.createComponent(StudentTimetablePage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/StudentPortal/my-day').flush(blob([]));

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(element.textContent).toContain('No lessons today');
    });
  });

  it('shows the seven days of this week with each day lessons', async () => {
    configure();
    const fixture = TestBed.createComponent(StudentTimetablePage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/StudentPortal/my-day').flush(blob([]));
    const week = http.match((request) => request.urlWithParams.startsWith('/api/StudentPortal/my-day?date='));
    expect(week).toHaveLength(7);
    week.forEach((request) =>
      request.flush([
        {
          id: '0190f3a0-0000-7000-8000-000000000021',
          courseId: '0190f3a0-0000-7000-8000-000000000022',
          courseName: 'Science',
          day: 'Monday',
          start: '11:00:00',
          end: '12:00:00',
          campusId: null,
          room: null,
        },
      ]),
    );

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(element.textContent).toContain('This week');
      expect(element.querySelectorAll('.student-timetable__day-card')).toHaveLength(7);
      // The day list and the grid each show the lesson once per day.
      expect(element.textContent?.split('Science').length).toBe(15);
      expect(element.querySelectorAll('.student-timetable__grid tbody tr')).toHaveLength(1);
      expect(element.querySelectorAll('.student-timetable__grid .student-timetable__cell')).toHaveLength(7);
    });
  });

  it('shows an error for the week when the server refuses it', async () => {
    configure();
    const fixture = TestBed.createComponent(StudentTimetablePage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/StudentPortal/my-day').flush(blob([]));
    // forkJoin cancels the other day requests once one fails, so only the first one is answered.
    const [first] = http.match((request) => request.urlWithParams.startsWith('/api/StudentPortal/my-day?date='));
    first.flush({ title: 'Forbidden' }, { status: 403, statusText: 'Forbidden' });

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(element.textContent).toContain('The week could not be loaded');
    });
  });
});
