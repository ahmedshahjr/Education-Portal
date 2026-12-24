import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { API_BASE_URL } from '../../web-api-client';
import { AuditPage } from './audit.page';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

/** The generated client reads each body from a Blob asynchronously, so a test waits for it to settle. */
const settle = () => new Promise((resolve) => setTimeout(resolve, 20));

/** Re-renders until the text shows, up to about 2 seconds, so a slow response read does not fail the test. */
async function waitForText(fixture: ComponentFixture<unknown>, text: string): Promise<void> {
  for (let attempt = 0; attempt < 200; attempt++) {
    fixture.detectChanges();
    if ((fixture.nativeElement as HTMLElement).textContent?.includes(text)) {
      return;
    }
    await new Promise((resolve) => setTimeout(resolve, 10));
  }
}

const ROW = {
  occurredAt: '2026-12-10T09:30:00Z',
  actorUserId: 'user-1',
  actorName: 'Ali Khan',
  entityType: 'Campus',
  entityId: 'campus-1',
  action: 'Changed',
  changes: JSON.stringify([{ property: 'Name', old: 'North', new: 'Main' }]),
};

describe('AuditPage (integration)', () => {
  let fixture: ComponentFixture<AuditPage>;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(AuditPage);
    fixture.detectChanges();
  });

  afterEach(() => http.verify());

  it('loads the first page without filters and shows the change', async () => {
    const req = http.expectOne((r) => r.url.startsWith('/api/ChangeAudit?'));
    expect(req.request.url).toContain('skip=0');
    expect(req.request.url).not.toContain('entityType');
    req.flush(json([ROW]));

    // Wait for the rendered row, not a fixed delay: the body is read from a Blob asynchronously.
    await waitForText(fixture, 'Ali Khan');
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Ali Khan');
    expect(text).toContain('Campus');
  });

  it('applies the record and date filters on submit, sending the calendar day as its key', async () => {
    http.expectOne((r) => r.url.startsWith('/api/ChangeAudit?')).flush(json([]));
    await settle();

    const filters = fixture.componentInstance['filters'];
    filters.controls.entityType.setValue('Campus');
    filters.controls.fromDate.setValue(new Date(2026, 11, 1));
    filters.controls.toDate.setValue(new Date(2026, 11, 31));
    fixture.componentInstance['applyFilters']();

    const req = http.expectOne((r) => r.url.startsWith('/api/ChangeAudit?'));
    const query = new URL(req.request.url, 'http://localhost').searchParams;
    expect(query.get('entityType')).toBe('Campus');
    expect(query.get('from')).toBe('2026-12-01T00:00:00.000Z');
    expect(query.get('to')).toBe('2026-12-31T23:59:59.000Z');
    req.flush(json([]));
  });

  it('shows the empty state when no change matches', async () => {
    http.expectOne((r) => r.url.startsWith('/api/ChangeAudit?')).flush(json([]));

    // The client reads the body asynchronously, so wait for the rendered state instead of a fixed delay.
    await waitForText(fixture, 'No changes recorded yet');
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('No changes recorded yet');
  });

  it('shows the error state with a retry when the history cannot be loaded', async () => {
    http
      .expectOne((r) => r.url.startsWith('/api/ChangeAudit?'))
      .flush(json({ title: 'Server error' }), { status: 500, statusText: 'Server Error' });

    await waitForText(fixture, 'The change history could not be loaded');
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('The change history could not be loaded');
  });
});
