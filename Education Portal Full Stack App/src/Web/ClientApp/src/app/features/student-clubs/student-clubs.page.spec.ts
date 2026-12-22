import { HttpTestingController } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it } from 'vitest';
import { configureStudentPortalTesting, expectScreenToShow, jsonBody } from '../student-portal/student-portal.testing';
import { StudentClubsPage } from './student-clubs.page';

describe('StudentClubsPage', () => {
  it('shows each club the student belongs to with its description', async () => {
    configureStudentPortalTesting();
    const fixture = TestBed.createComponent(StudentClubsPage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/StudentPortal/me/clubs').flush(
      jsonBody([
        {
          id: '0190f3a0-0000-7000-8000-000000000010',
          campusId: '0190f3a0-0000-7000-8000-000000000011',
          name: 'Robotics',
          description: 'Build and program robots.',
        },
      ])
    );

    await expectScreenToShow(fixture, 'Robotics');
    const element = fixture.nativeElement as HTMLElement;
    expect(element.textContent).toContain('Build and program robots.');
  });

  it('shows the empty state when the student is in no club', async () => {
    configureStudentPortalTesting();
    const fixture = TestBed.createComponent(StudentClubsPage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/StudentPortal/me/clubs').flush(jsonBody([]));

    await expectScreenToShow(fixture, 'You are not in a club yet');
  });

  it('shows the load error', async () => {
    configureStudentPortalTesting();
    const fixture = TestBed.createComponent(StudentClubsPage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/StudentPortal/me/clubs').flush(jsonBody({ title: 'Forbidden', status: 403 }), { status: 403, statusText: 'Forbidden' });

    await expectScreenToShow(fixture, 'Your clubs could not be loaded');
  });
});
