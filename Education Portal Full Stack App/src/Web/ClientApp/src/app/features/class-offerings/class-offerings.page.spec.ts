import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { describe, expect, it, vi } from 'vitest';
import { RightsService } from '../../core/rights/rights.service';
import { answerQuestion } from '../../shared/testing/form-test-helpers';
import { until } from '../../shared/testing/http-test-helpers';
import { API_BASE_URL, ClassLevel } from '../../web-api-client';
import { ClassOfferingsPage } from './class-offerings.page';

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const CAMPUS = '0190f3a0-0000-7000-8000-000000000003';

async function render(offerings: unknown[] = [], granted: readonly string[] = ['View', 'Create', 'Edit', 'Delete']) {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }, provideRouter([])],
  });
  const fixture = TestBed.createComponent(ClassOfferingsPage);
  const http = TestBed.inject(HttpTestingController);
  await loadSchoolRights(http, granted);
  fixture.detectChanges();
  http.expectOne('/api/Campuses').flush(blob([{ id: CAMPUS, name: 'Main campus' }]));
  await vi.waitFor(() => http.expectOne((r) => r.url.startsWith('/api/ClassOfferings')).flush(blob(offerings)));
  const element = fixture.nativeElement as HTMLElement;
  await fixture.whenStable();
  fixture.detectChanges();
  return { fixture, http, element };
}

/** Loads the signed-in user's rights in the School module, which decide what the add, edit and delete buttons show. */
async function loadSchoolRights(http: HttpTestingController, granted: readonly string[]): Promise<void> {
  const rights = granted.map((right) => ({ right, allCampuses: true, campusIds: [] }));
  const loaded = firstValueFrom(TestBed.inject(RightsService).load());
  http.expectOne('/api/Users/me/rights').flush(blob({ isParent: false, modules: [{ module: 'School', rights }] }));
  await loaded;
}

const row = (id: string, campusId: string | null) => ({
  id,
  campusId,
  level: ClassLevel.Class1,
  academicYear: '2026-27',
  monthlyFee: 1000,
  currencyCode: 'PKR',
  seatsTotal: 30,
  seatsAvailable: 10,
});

describe('ClassOfferingsPage', () => {
  it('opens the form page for a new offering and for the row, and keeps the campus filter', async () => {
    const { fixture, element } = await render([row('main', CAMPUS)]);
    const href = (selector: string) => element.querySelector(selector)?.getAttribute('href');
    await until(fixture, () => expect(href('a[aria-label="Edit Class 1 2026-27"]')).toBe('/class-offerings/main/edit'));
    expect(href('a[href^="/class-offerings/new"]')).toBe('/class-offerings/new');

    (fixture.componentInstance as unknown as { selectedCampusId: { set(id: string): void } }).selectedCampusId.set(CAMPUS);
    fixture.detectChanges();

    expect(href('a[aria-label="Edit Class 1 2026-27"]')).toBe(`/class-offerings/main/edit?campusId=${CAMPUS}`);
    expect(href('a[href^="/class-offerings/new"]')).toBe(`/class-offerings/new?campusId=${CAMPUS}`);
  });

  it('deletes an offering only after the question that names it', async () => {
    const { fixture, http, element } = await render([row('main', CAMPUS)]);
    await until(fixture, () => expect(element.querySelector('.mm-delete-btn')).not.toBeNull());

    element.querySelector<HTMLButtonElement>('button[aria-label="Delete Class 1 2026-27"]')!.click();
    http.expectNone((r) => r.method === 'DELETE');
    await answerQuestion('Class 1 2026-27', 'Delete');

    http.expectOne({ method: 'DELETE', url: '/api/ClassOfferings/main' }).flush(null);
    await vi.waitFor(() => http.expectOne('/api/Campuses').flush(blob([])));
  });

  it('shows no add, edit or delete button to a user who may only view', async () => {
    const { fixture, element } = await render([row('main', CAMPUS)], ['View']);
    await until(fixture, () => expect(element.textContent).toContain('2026-27'));

    expect(element.querySelector('a[href^="/class-offerings"], .mm-delete-btn')).toBeNull();
  });

  it('shows every offering for all campuses, and only a campus with its school-wide offerings when one is chosen', async () => {
    const { fixture } = await render([row('school', null), row('main', CAMPUS), row('other', '0190f3a0-0000-7000-8000-000000000009')]);
    const page = fixture.componentInstance as unknown as { visibleOfferings(): { id: string }[]; selectedCampusId: { set(id: string | null): void } };

    // The generated client reads the response blob asynchronously, so the rows arrive after a tick.
    await vi.waitFor(() => expect(page.visibleOfferings().map((o) => o.id)).toEqual(['school', 'main', 'other']));

    page.selectedCampusId.set(CAMPUS);
    fixture.detectChanges();
    expect(page.visibleOfferings().map((o) => o.id)).toEqual(['school', 'main']);

    page.selectedCampusId.set('0190f3a0-0000-7000-8000-00000000000e');
    expect(page.visibleOfferings().map((o) => o.id)).toEqual(['school']);
  });
});
