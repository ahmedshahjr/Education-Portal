import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { provideRouter } from '@angular/router';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL } from '../../web-api-client';
import { ClubProfilePage } from './club-profile.page';
import { ClubRosterComponent } from './club-roster.component';

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const CLUB = '0190f3a0-0000-7000-8000-000000000020';
const CAMPUS = '0190f3a0-0000-7000-8000-000000000003';

const detail = {
  club: { id: CLUB, campusId: CAMPUS, name: 'Robotics', members: 1, seatCapacity: 30, category: 'Academic', isActive: true },
  members: [{ studentId: 'stu-1', name: 'Ali Khan' }],
  achievements: [],
};

async function render() {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([]), { provide: API_BASE_URL, useValue: '' }],
  });
  const fixture = TestBed.createComponent(ClubProfilePage);
  fixture.componentRef.setInput('id', CLUB);
  fixture.detectChanges();
  const http = TestBed.inject(HttpTestingController);
  const element = fixture.nativeElement as HTMLElement;
  return { fixture, http, element };
}

async function until(fixture: { detectChanges(): void }, check: () => void) {
  await vi.waitFor(() => {
    fixture.detectChanges();
    check();
  });
}

describe('ClubProfilePage', () => {
  it('shows the club in the URL with its roster and a link back to the list', async () => {
    const { fixture, http, element } = await render();
    http.expectOne(`/api/Clubs/${CLUB}`).flush(blob(detail));

    await until(fixture, () => expect(element.textContent).toContain('Ali Khan'));

    expect(element.querySelector('h1')?.textContent).toContain('Robotics');
    expect(element.querySelector('a[href="/clubs"]')).not.toBeNull();
    await vi.waitFor(() => http.expectOne((r) => r.url === `/api/Students?campusId=${CAMPUS}`).flush(blob([])));
  });

  it('removes a member and reads the club again', async () => {
    const { fixture, http, element } = await render();
    http.expectOne(`/api/Clubs/${CLUB}`).flush(blob(detail));
    await until(fixture, () => expect(fixture.debugElement.query(By.directive(ClubRosterComponent))).not.toBeNull());

    [...element.querySelectorAll('button')].find((b) => b.textContent?.includes('Remove'))!.click();

    const remove = http.expectOne((r) => r.method === 'DELETE');
    expect(remove.request.url).toContain(`/api/Clubs/${CLUB}/members`);
    remove.flush(null);
    await vi.waitFor(() => http.expectOne(`/api/Clubs/${CLUB}`).flush(blob({ ...detail, members: [] })));
    await until(fixture, () => expect(element.textContent).toContain('No students on the roster yet.'));
  });

  it('says why a club the server refuses is not shown', async () => {
    const { fixture, http, element } = await render();

    http.expectOne(`/api/Clubs/${CLUB}`).flush(new Blob(['{}']), { status: 403, statusText: 'Forbidden' });

    await until(fixture, () => expect(element.querySelector('[role="alert"]')?.textContent).toContain('permission'));
  });
});
