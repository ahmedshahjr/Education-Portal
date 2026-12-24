import { HttpTestingController } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it } from 'vitest';
import { configureStudentPortalTesting, expectScreenToShow, jsonBody } from '../student-portal/student-portal.testing';
import { StudentAttendancePage } from './student-attendance.page';

const monthUrl = '/api/StudentPortal/me/attendance/month';

describe('StudentAttendancePage', () => {
  it('shows the days of the month, the status of each day and the month percentage', async () => {
    configureStudentPortalTesting();
    const fixture = TestBed.createComponent(StudentAttendancePage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne((request) => request.url.startsWith(monthUrl)).flush(
      jsonBody({
        year: 2026,
        month: 11,
        days: [
          { date: '2026-11-05', sectionId: '0190f3a0-0000-7000-8000-000000000002', sectionName: 'Grade 5 - A', status: 'Present' },
          { date: '2026-11-06', sectionId: '0190f3a0-0000-7000-8000-000000000002', sectionName: 'Grade 5 - A', status: 'Late' },
        ],
        counts: { present: 1, absent: 0, late: 1, excused: 0, halfDay: 0, percentage: 80 },
      })
    );

    await expectScreenToShow(fixture, 'Attendance this month');
    const element = fixture.nativeElement as HTMLElement;
    expect(element.textContent).toContain('80%');
    expect(element.querySelector('table.student-attendance__calendar')).not.toBeNull();
    expect(element.textContent).toContain('Grade 5 - A');
    expect(element.textContent).toContain('Late');
  });

  it('shows the empty state when no attendance is recorded in the month', async () => {
    configureStudentPortalTesting();
    const fixture = TestBed.createComponent(StudentAttendancePage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne((request) => request.url.startsWith(monthUrl)).flush(
      jsonBody({ year: 2026, month: 11, days: [], counts: { present: 0, absent: 0, late: 0, excused: 0, halfDay: 0, percentage: null } })
    );

    await expectScreenToShow(fixture, 'No attendance recorded this month');
  });

  it('asks the server for the previous month when the student steps back', async () => {
    configureStudentPortalTesting();
    const fixture = TestBed.createComponent(StudentAttendancePage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne((request) => request.url.startsWith(monthUrl)).flush(
      jsonBody({ year: 0, month: 0, days: [], counts: { present: 0, absent: 0, late: 0, excused: 0, halfDay: 0, percentage: null } })
    );
    await expectScreenToShow(fixture, 'No attendance recorded this month');

    const previous = (fixture.nativeElement as HTMLElement).querySelector<HTMLButtonElement>('button[aria-label="Previous month"]');
    previous?.click();
    fixture.detectChanges();

    const request = http.expectOne((r) => r.url.startsWith(monthUrl));
    const params = new URL(request.request.urlWithParams, 'http://localhost').searchParams;
    const expected = new Date();
    const previousMonth = expected.getMonth() === 0 ? 12 : expected.getMonth();
    expect(Number(params.get('month'))).toBe(previousMonth);
    request.flush(jsonBody({ year: 0, month: 0, days: [], counts: { present: 0, absent: 0, late: 0, excused: 0, halfDay: 0, percentage: null } }));
  });

  it('shows the load error with a retry', async () => {
    configureStudentPortalTesting();
    const fixture = TestBed.createComponent(StudentAttendancePage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne((request) => request.url.startsWith(monthUrl)).flush(jsonBody({ title: 'Forbidden', status: 403 }), { status: 403, statusText: 'Forbidden' });

    await expectScreenToShow(fixture, 'Your attendance could not be loaded');
  });
});
