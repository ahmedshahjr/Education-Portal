import { HttpTestingController } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { configureStudentPortalTesting, jsonBody } from '../student-portal/student-portal.testing';
import { StudentAttendancePage } from './student-attendance.page';

describe('StudentAttendancePage', () => {
  it('shows each course with its counts and attendance percentage', async () => {
    configureStudentPortalTesting();
    const fixture = TestBed.createComponent(StudentAttendancePage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/StudentPortal/me/attendance').flush(
      jsonBody([
        {
          courseId: '0190f3a0-0000-7000-8000-000000000002',
          courseName: 'Math',
          counts: { present: 8, absent: 2, late: 0, excused: 1, halfDay: 0, percentage: 80 },
        },
      ])
    );

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(element.textContent).toContain('Math');
    });
    expect(element.textContent).toContain('80%');
    expect(element.querySelector('table')).not.toBeNull();
  });

  it('shows the empty state when no attendance is recorded', async () => {
    configureStudentPortalTesting();
    const fixture = TestBed.createComponent(StudentAttendancePage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/StudentPortal/me/attendance').flush(jsonBody([]));

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(element.textContent).toContain('No attendance recorded yet');
    });
  });

  it('shows the load error with a retry', async () => {
    configureStudentPortalTesting();
    const fixture = TestBed.createComponent(StudentAttendancePage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/StudentPortal/me/attendance').flush(jsonBody({ title: 'Forbidden', status: 403 }), { status: 403, statusText: 'Forbidden' });

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(element.textContent).toContain('Your attendance could not be loaded');
    });
  });
});
