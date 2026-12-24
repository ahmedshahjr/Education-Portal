import { HttpTestingController } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it } from 'vitest';
import { configureStudentPortalTesting, expectScreenToShow, jsonBody } from '../student-portal/student-portal.testing';
import { StudentAttendancePage } from './student-attendance.page';

describe('StudentAttendancePage', () => {
  it('shows each section with its counts and attendance percentage', async () => {
    configureStudentPortalTesting();
    const fixture = TestBed.createComponent(StudentAttendancePage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/StudentPortal/me/attendance').flush(
      jsonBody([
        {
          sectionId: '0190f3a0-0000-7000-8000-000000000002',
          sectionName: 'Grade 5 - A',
          counts: { present: 8, absent: 2, late: 0, excused: 1, halfDay: 0, percentage: 80 },
        },
      ])
    );

    await expectScreenToShow(fixture, 'Grade 5 - A');
    const element = fixture.nativeElement as HTMLElement;
    expect(element.textContent).toContain('80%');
    expect(element.querySelector('table')).not.toBeNull();
  });

  it('shows the empty state when no attendance is recorded', async () => {
    configureStudentPortalTesting();
    const fixture = TestBed.createComponent(StudentAttendancePage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/StudentPortal/me/attendance').flush(jsonBody([]));

    await expectScreenToShow(fixture, 'No attendance recorded yet');
  });

  it('shows the load error with a retry', async () => {
    configureStudentPortalTesting();
    const fixture = TestBed.createComponent(StudentAttendancePage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/StudentPortal/me/attendance').flush(jsonBody({ title: 'Forbidden', status: 403 }), { status: 403, statusText: 'Forbidden' });

    await expectScreenToShow(fixture, 'Your attendance could not be loaded');
  });
});
