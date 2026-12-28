import { HttpTestingController } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { configureStudentPortalTesting, expectScreenToShow, jsonBody } from '../student-portal/student-portal.testing';
import { StudentClubsPage } from './student-clubs.page';

/** Opens the page and answers its clubs and achievements requests. */
const openPage = (clubs: unknown[], achievements: unknown[] = [], available: unknown[] = []) => {
  configureStudentPortalTesting();
  const fixture = TestBed.createComponent(StudentClubsPage);
  const http = TestBed.inject(HttpTestingController);
  fixture.detectChanges();
  http.expectOne('/api/StudentPortal/me/clubs').flush(jsonBody(clubs));
  http.expectOne('/api/StudentPortal/me/achievements').flush(jsonBody(achievements));
  http.expectOne('/api/StudentPortal/me/available-clubs').flush(jsonBody(available));
  return fixture;
};

const robotics = {
  id: '0190f3a0-0000-7000-8000-000000000010',
  campusId: '0190f3a0-0000-7000-8000-000000000011',
  name: 'Robotics',
  description: 'Build and program robots.',
};

const chess = {
  id: '0190f3a0-0000-7000-8000-000000000030',
  campusId: '0190f3a0-0000-7000-8000-000000000011',
  name: 'Chess',
  description: 'Weekly matches.',
};

const chessCup = {
  id: '0190f3a0-0000-7000-8000-000000000020',
  title: 'Chess cup',
  category: 'Sports',
  achievedOn: '2026-06-01',
  remarks: null,
};

describe('StudentClubsPage', () => {
  it('shows each club the student belongs to with its description', async () => {
    const fixture = openPage([robotics]);

    await expectScreenToShow(fixture, 'Robotics');
    const element = fixture.nativeElement as HTMLElement;
    expect(element.textContent).toContain('Build and program robots.');
  });

  it('shows the empty state when the student is in no club', async () => {
    const fixture = openPage([]);

    await expectScreenToShow(fixture, 'You are not in a club yet');
  });

  it('shows each achievement with its category', async () => {
    const fixture = openPage([robotics], [chessCup]);

    await expectScreenToShow(fixture, 'Chess cup');
    const element = fixture.nativeElement as HTMLElement;
    expect(element.textContent).toContain('Sports');
  });

  it('shows the empty state when the student has no achievement yet', async () => {
    const fixture = openPage([robotics], []);

    await expectScreenToShow(fixture, 'No achievements yet');
  });

  it('shows the load error', async () => {
    configureStudentPortalTesting();
    const fixture = TestBed.createComponent(StudentClubsPage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/StudentPortal/me/clubs').flush(jsonBody({ title: 'Forbidden', status: 403 }), { status: 403, statusText: 'Forbidden' });
    http.expectOne('/api/StudentPortal/me/achievements').flush(jsonBody([]));

    await expectScreenToShow(fixture, 'Your clubs could not be loaded');
  });

  it('lists the clubs the student can ask to join, and sends the request', async () => {
    const fixture = openPage([], [], [{ ...chess, hasPendingRequest: false }]);
    const http = TestBed.inject(HttpTestingController);
    const element = fixture.nativeElement as HTMLElement;
    await expectScreenToShow(fixture, 'Chess');

    const button = [...element.querySelectorAll('button')].find((b) => b.textContent?.trim() === 'Request to join')!;
    button.click();
    fixture.detectChanges();

    http.expectOne(`/api/StudentPortal/me/clubs/${chess.id}/join-requests`).flush(null, { status: 204, statusText: 'No Content' });
    http.expectOne('/api/StudentPortal/me/clubs').flush(jsonBody([]));
    http.expectOne('/api/StudentPortal/me/achievements').flush(jsonBody([]));
    http.expectOne('/api/StudentPortal/me/available-clubs').flush(jsonBody([{ ...chess, hasPendingRequest: true }]));
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Request sent');
    });
  });
});
