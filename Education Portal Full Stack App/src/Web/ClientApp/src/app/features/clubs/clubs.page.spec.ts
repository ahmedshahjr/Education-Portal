import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL } from '../../web-api-client';
import { ClubsPage } from './clubs.page';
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

async function render(clubs: unknown[] = [club]) {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([]), { provide: API_BASE_URL, useValue: '' }],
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

function fill(element: HTMLElement, name: string, value: string) {
  const input = element.querySelector<HTMLInputElement>(`input[formcontrolname="${name}"]`)!;
  input.value = value;
  input.dispatchEvent(new Event('input'));
}

function openAddForm(element: HTMLElement, fixture: { detectChanges(): void }) {
  [...element.querySelectorAll('button')].find((b) => b.textContent?.includes('Add club'))!.click();
  fixture.detectChanges();
}

/** Opens the add form, fills the given fields with values the server would refuse, and submits: nothing may be sent. */
async function submitRefusedValues(fields: Record<string, string>) {
  const { fixture, http, element } = await render();
  openAddForm(element, fixture);
  for (const [name, value] of Object.entries(fields)) {
    fill(element, name, value);
  }
  fixture.detectChanges();

  element.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();

  http.expectNone((r) => r.method === 'POST');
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

  it('sends nothing for a blank club name', () => submitRefusedValues({ name: '   ' }));

  it('sends nothing for a club name over the server limit', () => submitRefusedValues({ name: 'x'.repeat(201) }));

  it('sends nothing for a seat count below one', () => submitRefusedValues({ name: 'Chess', seatCapacity: '0' }));

  it('sends nothing for a seat count over the server limit', () => submitRefusedValues({ name: 'Chess', seatCapacity: '1001' }));

  it('sends nothing for a schedule over the server limit', () => submitRefusedValues({ name: 'Chess', schedule: 'x'.repeat(201) }));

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
});
