import { By } from '@angular/platform-browser';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { openedDialog, provideRights } from '../../shared/testing/form-test-helpers';
import { buttonWithText, json, mountProfile, until } from '../../shared/testing/http-test-helpers';
import { AccessRight } from '../../web-api-client';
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
  afterEach(() => document.querySelectorAll('.cdk-overlay-container').forEach((overlay) => overlay.replaceChildren()));

  it('shows the club in the URL with its roster and a link back to the list', async () => {
    const { fixture, http, element } = mountProfile(ClubProfilePage, CLUB, [provideRights(...Object.values(AccessRight))]);
    http.expectOne(`/api/Clubs/${CLUB}`).flush(json(detail));

    await until(fixture, () => expect(element.textContent).toContain('Ali Khan'));

    expect(element.querySelector('h1')?.textContent).toContain('Robotics');
    expect(element.querySelector('a[href="/clubs"]')).not.toBeNull();
    await vi.waitFor(() => http.expectOne((r) => r.url === `/api/Students?campusId=${CAMPUS}`).flush(json([])));
  });

  it('removes a member and reads the club again', async () => {
    const { fixture, http, element } = mountProfile(ClubProfilePage, CLUB, [provideRights(...Object.values(AccessRight))]);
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
    const { fixture, http, element } = mountProfile(ClubProfilePage, CLUB, [provideRights(...Object.values(AccessRight))]);

    http.expectOne(`/api/Clubs/${CLUB}`).flush(new Blob(['{}']), { status: 403, statusText: 'Forbidden' });

    await until(fixture, () => expect(element.querySelector('[role="alert"]')?.textContent).toContain('permission'));
  });

  /** Opens the club with these rights and answers its students. */
  async function openClub(...rights: AccessRight[]) {
    const page = mountProfile(ClubProfilePage, CLUB, [provideRights(AccessRight.View, ...rights)]);
    page.http.expectOne(`/api/Clubs/${CLUB}`).flush(json(detail));
    const students = [{ id: 'stu-1', firstName: 'Ali', lastName: 'Khan' }, { id: 'stu-2', firstName: 'Sara', lastName: 'Ahmed' }];
    await vi.waitFor(() => page.http.expectOne((r) => r.url === `/api/Students?campusId=${CAMPUS}`).flush(json(students)));
    await until(page.fixture, () => expect(page.element.querySelector('.mm-clubs__list')?.textContent).toContain('Ali Khan'));
    const tab = async (name: string) => {
      [...page.element.querySelectorAll<HTMLElement>('[role="tab"]')].find((item) => item.textContent?.trim() === name)!.click();
      await until(page.fixture, () => expect(page.element.textContent).toContain('No achievements logged'));
    };
    return { ...page, tab };
  }

  it('offers only the students who are not on the roster yet', async () => {
    const { fixture, element } = await openClub(AccessRight.Edit);
    await until(fixture, () => expect(buttonWithText(element, 'Add to roster')!.disabled).toBe(false));

    buttonWithText(element, 'Add to roster')!.click();
    const dialog = await openedDialog('app-add-club-member-dialog');
    dialog.querySelector<HTMLElement>('mat-select')!.click();

    await vi.waitFor(() => expect([...document.querySelectorAll('mat-option')].map((item) => item.textContent?.trim())).toEqual(['Sara Ahmed']));
  });

  it('opens the achievement form with the name of the club', async () => {
    const { fixture, element, tab } = await openClub(AccessRight.Create);
    await tab('Achievements');
    await until(fixture, () => expect(buttonWithText(element, 'Log achievement')!.disabled).toBe(false));

    buttonWithText(element, 'Log achievement')!.click();

    expect((await openedDialog('app-log-achievement-dialog')).textContent).toContain('Robotics');
  });

  it('shows no buttons to someone who may only look', async () => {
    const { element, tab } = await openClub();

    expect(buttonWithText(element, 'Add to roster')).toBeUndefined();
    expect(buttonWithText(element, 'Remove')).toBeUndefined();
    await tab('Achievements');
    expect(buttonWithText(element, 'Log achievement')).toBeUndefined();
  });
});
