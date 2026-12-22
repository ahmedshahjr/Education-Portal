import { HttpTestingController } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it } from 'vitest';
import { configureStudentPortalTesting, expectScreenToShow, jsonBody } from '../student-portal/student-portal.testing';
import { StudentHomeworkPage } from './student-homework.page';

describe('StudentHomeworkPage', () => {
  it('shows each assignment with its course and how it is submitted', async () => {
    configureStudentPortalTesting();
    const fixture = TestBed.createComponent(StudentHomeworkPage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/StudentPortal/me/homework').flush(
      jsonBody([
        {
          id: '0190f3a0-0000-7000-8000-000000000003',
          courseId: '0190f3a0-0000-7000-8000-000000000004',
          courseName: 'Math',
          campusId: '0190f3a0-0000-7000-8000-000000000005',
          title: 'Fractions worksheet',
          instructions: 'Solve questions 1 to 10.',
          publishedAt: '2026-12-21T09:00:00Z',
          dueAt: '2026-12-24T09:00:00Z',
          submissionMode: 'DigitalUpload',
        },
      ])
    );

    await expectScreenToShow(fixture, 'Fractions worksheet');
    const element = fixture.nativeElement as HTMLElement;
    expect(element.textContent).toContain('Math');
    expect(element.textContent).toContain('Upload online');
  });

  it('shows the empty state when no homework is published', async () => {
    configureStudentPortalTesting();
    const fixture = TestBed.createComponent(StudentHomeworkPage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/StudentPortal/me/homework').flush(jsonBody([]));

    await expectScreenToShow(fixture, 'No homework yet');
  });

  it('shows the load error with a retry', async () => {
    configureStudentPortalTesting();
    const fixture = TestBed.createComponent(StudentHomeworkPage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/StudentPortal/me/homework').flush(jsonBody({ title: 'Forbidden', status: 403 }), { status: 403, statusText: 'Forbidden' });

    await expectScreenToShow(fixture, 'Your homework could not be loaded');
  });

  it('sends the hand-in for the assignment when the student marks it', async () => {
    configureStudentPortalTesting();
    const fixture = TestBed.createComponent(StudentHomeworkPage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    const assignmentId = '0190f3a0-0000-7000-8000-000000000003';
    http.expectOne('/api/StudentPortal/me/homework').flush(
      jsonBody([
        {
          id: assignmentId,
          courseId: '0190f3a0-0000-7000-8000-000000000004',
          courseName: 'Math',
          campusId: '0190f3a0-0000-7000-8000-000000000005',
          title: 'Fractions worksheet',
          instructions: null,
          publishedAt: '2026-12-21T09:00:00Z',
          dueAt: '2026-12-24T09:00:00Z',
          submissionMode: 'DigitalUpload',
          submittedAt: null,
        },
      ])
    );
    await expectScreenToShow(fixture, 'Fractions worksheet');

    const button = (fixture.nativeElement as HTMLElement).querySelector('button') as HTMLButtonElement;
    button.click();

    const hand = http.expectOne(`/api/StudentPortal/me/homework/${assignmentId}/submit`);
    expect(hand.request.method).toBe('POST');
    hand.flush(null, { status: 204, statusText: 'No Content' });
  });

  it('shows when the student handed the assignment in', async () => {
    configureStudentPortalTesting();
    const fixture = TestBed.createComponent(StudentHomeworkPage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/StudentPortal/me/homework').flush(
      jsonBody([
        {
          id: '0190f3a0-0000-7000-8000-000000000003',
          courseId: '0190f3a0-0000-7000-8000-000000000004',
          courseName: 'Math',
          campusId: '0190f3a0-0000-7000-8000-000000000005',
          title: 'Fractions worksheet',
          instructions: null,
          publishedAt: '2026-12-21T09:00:00Z',
          dueAt: '2026-12-24T09:00:00Z',
          submissionMode: 'DigitalUpload',
          submittedAt: '2026-12-22T10:00:00Z',
        },
      ])
    );

    await expectScreenToShow(fixture, 'Fractions worksheet');
    const element = fixture.nativeElement as HTMLElement;
    expect(element.textContent).toContain('Handed in on');
    expect(element.querySelector('button')).toBeNull();
  });
});
