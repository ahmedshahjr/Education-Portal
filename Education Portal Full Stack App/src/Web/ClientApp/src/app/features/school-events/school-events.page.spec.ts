import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { FormGroup } from '@angular/forms';
import { MatDialog } from '@angular/material/dialog';
import { describe, expect, it, vi } from 'vitest';
import { openedDialog, provideRights } from '../../shared/testing/form-test-helpers';
import { AccessRight, API_BASE_URL } from '../../web-api-client';
import { SchoolEventsPage } from './school-events.page';

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

interface Host {
  range: { setValue(value: unknown): void };
}

async function render(rights: readonly AccessRight[] = Object.values(AccessRight)) {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }, provideRights(...rights)],
  });
  const fixture = TestBed.createComponent(SchoolEventsPage);
  const http = TestBed.inject(HttpTestingController);
  fixture.detectChanges();
  http
    .expectOne((r) => r.url.startsWith('/api/SchoolEvents'))
    .flush(
      blob([
        { id: 'e2', title: 'Sports day', startsAt: '2026-11-20T08:00:00Z', endsAt: '2026-11-20T12:00:00Z', audience: 'Students' },
        { id: 'e1', title: 'Parent meeting', startsAt: '2026-11-10T08:00:00Z', endsAt: '2026-11-10T09:00:00Z', audience: 'Parents' },
      ])
    );
  const element = fixture.nativeElement as HTMLElement;
  await vi.waitFor(async () => {
    await fixture.whenStable();
    fixture.detectChanges();
    expect(element.textContent).toContain('Sports day');
  });
  return { fixture, http, element, host: fixture.componentInstance as unknown as Host };
}

describe('SchoolEventsPage', () => {
  it('asks for the events of the current month to begin with', async () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
    });
    TestBed.createComponent(SchoolEventsPage).detectChanges();

    const request = TestBed.inject(HttpTestingController).expectOne((r) => r.url.startsWith('/api/SchoolEvents'));

    // The generated client sends the range as full timestamps; the first one is the start of this month, local time.
    const from = new Date(new URL(request.request.urlWithParams, 'http://localhost').searchParams.get('From') ?? '');
    const now = new Date();
    expect(from.getTime()).toBe(new Date(now.getFullYear(), now.getMonth(), 1).getTime());
  });

  it('lists the events in time order with who they are for', async () => {
    const { element } = await render();

    const text = element.textContent ?? '';
    expect(text.indexOf('Parent meeting')).toBeLessThan(text.indexOf('Sports day'));
    expect(text).toContain('Parents');
    expect(text).toContain('Students');
  });

  it('adds an event from the dialog and reads the events again', async () => {
    const { http, element } = await render();
    [...element.querySelectorAll('button')].find((b) => b.textContent?.includes('Add event'))!.click();
    const dialog = await openedDialog('app-school-event-form-dialog');
    (TestBed.inject(MatDialog).openDialogs[0].componentInstance as { form: FormGroup }).form.patchValue({ title: 'Science fair', startsAt: '2026-11-25T09:00', endsAt: '2026-11-25T12:00' });

    dialog.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();

    http.expectOne({ method: 'POST', url: '/api/SchoolEvents' }).flush(blob('e3'));
    await vi.waitFor(() => http.expectOne((r) => r.url.startsWith('/api/SchoolEvents') && r.method === 'GET').flush(blob([])));
  });

  it('hides Add event from a user who may only view', async () => {
    const { element } = await render([AccessRight.View]);

    expect(element.textContent).not.toContain('Add event');
  });

  it('does not ask for events when the dates are not a range', async () => {
    const { fixture, http, element, host } = await render();
    host.range.setValue({ from: '2026-12-01', to: '2026-11-01' });
    fixture.detectChanges();

    element.querySelector<HTMLButtonElement>('form button[type="submit"]')!.click();
    fixture.detectChanges();

    http.expectNone((r) => r.url.startsWith('/api/SchoolEvents'));
    expect(element.textContent).toContain('not before it');
  });
});
