import { By } from '@angular/platform-browser';
import { describe, expect, it, vi } from 'vitest';
import { json, mountProfile, until } from '../../shared/testing/http-test-helpers';
import { ClubProfilePage } from './club-profile.page';
import { ClubRosterComponent } from './club-roster.component';

const CLUB = '0190f3a0-0000-7000-8000-000000000020';
const CAMPUS = '0190f3a0-0000-7000-8000-000000000003';

const detail = {
  club: { id: CLUB, campusId: CAMPUS, name: 'Robotics', members: 1, seatCapacity: 30, category: 'Academic', isActive: true },
  members: [{ studentId: 'stu-1', name: 'Ali Khan' }],
  achievements: [],
};

describe('ClubProfilePage', () => {
  it('shows the club in the URL with its roster and a link back to the list', async () => {
    const { fixture, http, element } = mountProfile(ClubProfilePage, CLUB);
    http.expectOne(`/api/Clubs/${CLUB}`).flush(json(detail));

    await until(fixture, () => expect(element.textContent).toContain('Ali Khan'));

    expect(element.querySelector('h1')?.textContent).toContain('Robotics');
    expect(element.querySelector('a[href="/clubs"]')).not.toBeNull();
    await vi.waitFor(() => http.expectOne((r) => r.url === `/api/Students?campusId=${CAMPUS}`).flush(json([])));
  });

  it('removes a member and reads the club again', async () => {
    const { fixture, http, element } = mountProfile(ClubProfilePage, CLUB);
    http.expectOne(`/api/Clubs/${CLUB}`).flush(json(detail));
    await until(fixture, () => expect(fixture.debugElement.query(By.directive(ClubRosterComponent))).not.toBeNull());

    [...element.querySelectorAll('button')].find((b) => b.textContent?.includes('Remove'))!.click();

    await until(fixture, () => expect(document.querySelector('.mm-confirm__item')?.textContent).toBe('Ali Khan'));
    http.expectNone((r) => r.method === 'DELETE');
    document.querySelector<HTMLButtonElement>('mat-dialog-container .mm-btn-danger')!.click();

    await vi.waitFor(() => expect(document.querySelector('mat-dialog-container')).toBeNull());
    const remove = http.expectOne((r) => r.method === 'DELETE');
    expect(remove.request.url).toContain(`/api/Clubs/${CLUB}/members`);
    remove.flush(null);
    await vi.waitFor(() => http.expectOne(`/api/Clubs/${CLUB}`).flush(json({ ...detail, members: [] })));
    await until(fixture, () => expect(element.textContent).toContain('No students on the roster yet.'));
  });

  it('says why a club the server refuses is not shown', async () => {
    const { fixture, http, element } = mountProfile(ClubProfilePage, CLUB);

    http.expectOne(`/api/Clubs/${CLUB}`).flush(new Blob(['{}']), { status: 403, statusText: 'Forbidden' });

    await until(fixture, () => expect(element.querySelector('[role="alert"]')?.textContent).toContain('permission'));
  });
});
