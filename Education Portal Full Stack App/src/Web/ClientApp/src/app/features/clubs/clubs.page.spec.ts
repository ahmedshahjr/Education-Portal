import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { describe, expect, it, vi } from 'vitest';
import { AccessRight, API_BASE_URL } from '../../web-api-client';
import { ClubsPage } from './clubs.page';
import { provideRights } from '../../shared/testing/form-test-helpers';
import { filterColumn } from '../../shared/testing/column-filter';

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const CAMPUS = '0190f3a0-0000-7000-8000-000000000003';
const CLUB = '0190f3a0-0000-7000-8000-000000000020';

const club = {
  id: CLUB,
  campusId: CAMPUS,
  campusName: 'Main campus',
  name: 'Robotics',
  description: 'Meets on Thursdays.',
  members: 4,
  seatCapacity: 30,
  category: 'Academic',
  schedule: 'Thursdays 3pm',
  isActive: true,
  facultyAdvisorId: undefined,
  facultyAdvisorName: undefined,
};

async function render(clubs: unknown[] = [club], rights: readonly AccessRight[] = Object.values(AccessRight)) {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([]), provideRights(...rights), { provide: API_BASE_URL, useValue: '' }],
  });
  const fixture = TestBed.createComponent(ClubsPage);
  const http = TestBed.inject(HttpTestingController);
  fixture.detectChanges();
  http.expectOne('/api/Campuses').flush(blob([{ id: CAMPUS, name: 'Main campus' }]));
  await vi.waitFor(() => http.expectOne((r) => r.url.startsWith('/api/Clubs')).flush(blob(clubs)));
  const element = fixture.nativeElement as HTMLElement;
  // The response body is read asynchronously, so wait until the list has replaced its loading text.
  await vi.waitFor(() => {
    fixture.detectChanges();
    expect(element.textContent).not.toContain('Loading clubs');
  });
  return { fixture, http, element };
}

describe('ClubsPage', () => {
  it('lists the clubs of the school with their members', async () => {
    const { element } = await render();

    const rows = [...element.querySelectorAll('tbody tr')];
    expect(rows).toHaveLength(1);
    expect(rows[0].textContent).toContain('Robotics');
    expect(rows[0].textContent).toContain('Main campus');
    expect(rows[0].textContent).toContain('4 / 30');
  });

  it('deactivates an active club with a status request and keeps it in the list', async () => {
    const { http, element } = await render();
    const deactivate = [...element.querySelectorAll('button')].find((b) => b.textContent?.includes('Deactivate'))!;

    deactivate.click();

    const request = http.expectOne((r) => r.url === `/api/Clubs/${CLUB}/status`);
    expect(request.request.method).toBe('POST');
    expect(JSON.parse(request.request.body as string)).toEqual({ isActive: false });
    request.flush(null);
  });

  it('filters the clubs by category and status from the column headers', async () => {
    const chess = { ...club, id: '0190f3a0-0000-7000-8000-000000000021', name: 'Chess', category: 'Sports', isActive: false };
    const { fixture, element } = await render([club, chess]);
    const names = () => [...element.querySelectorAll('tbody tr td:first-child')].map((cell) => cell.textContent?.trim());

    await filterColumn(fixture, 'Status', 'Inactive');
    expect(names()).toEqual(['Chess']);
    await filterColumn(fixture, 'Status');
    await filterColumn(fixture, 'Category', 'Academic');
    expect(names()).toEqual(['Robotics']);
  });

  it('opens the club page from a row, but not from its actions', async () => {
    const { http, element } = await render();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    expect(element.querySelector(`a[href="/clubs/${CLUB}"]`)).not.toBeNull();

    element.querySelector<HTMLElement>('tbody tr td:nth-child(2)')!.click();
    expect(navigate).toHaveBeenCalledExactlyOnceWith(['/clubs', CLUB]);

    [...element.querySelectorAll('button')].find((b) => b.textContent?.includes('Deactivate'))!.click();
    expect(navigate).toHaveBeenCalledOnce();
    http.expectOne((r) => r.url === `/api/Clubs/${CLUB}/status`);
  });

  it.each([
    [AccessRight.Create, ['Add club']],
    [AccessRight.Edit, ['Edit', 'Deactivate']],
    [AccessRight.Delete, []],
  ])('shows only what the right %s allows', async (right, expected) => {
    const { element } = await render([club], [AccessRight.View, right]);

    const shown = [...element.querySelectorAll('button, a')].map((node) => node.textContent!.trim());

    expect(shown.filter((text) => ['Add club', 'Edit', 'Deactivate'].includes(text))).toEqual(expected);
  });

  it('links to the form pages', async () => {
    const { element } = await render();

    expect(element.querySelector('a[href="/clubs/new"]')).not.toBeNull();
    expect(element.querySelector(`a[href="/clubs/${CLUB}/edit"]`)).not.toBeNull();
  });
});
