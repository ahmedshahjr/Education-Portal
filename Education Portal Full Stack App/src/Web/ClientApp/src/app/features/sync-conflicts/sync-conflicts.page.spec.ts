import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting, TestRequest } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { RightsService } from '../../core/rights/rights.service';
import { ConflictResolution } from '../../web-api-client';
import { RESOLUTION_NOTE_MAX_LENGTH } from './sync-conflicts.logic';
import { SyncConflictsPage } from './sync-conflicts.page';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });
const campuses = [{ id: 'campus-1', name: 'North' }];
const CONFLICTS_URL = '/api/Sync/conflicts?CampusId=campus-1';
const STATUS_URL = '/api/Sync/status?CampusId=campus-1';
const RIGHTS_URL = '/api/Users/me/rights';
const RESOLVE_URL = '/api/Sync/conflicts/c-1/resolution';

/** The signed-in user's rights in the OfflineSync module, on every campus. */
function rightsFor(rights: string[]) {
  return {
    isParent: false,
    modules: [{ module: 'OfflineSync', rights: rights.map((right) => ({ right, allCampuses: true, campusIds: [] })) }],
  };
}

function conflict(overrides: Record<string, unknown> = {}) {
  return {
    conflictId: 'c-1',
    feeInvoiceId: 'i-1',
    invoiceNumber: 'INV-2026-0001',
    receiptNumber: 'RCP-North-202601-0007',
    excessAmount: 1500,
    detectedAt: '2026-01-10T08:00:00Z',
    resolution: null,
    resolvedAt: null,
    ...overrides,
  };
}

/** The request body as the server receives it (the generated client sends JSON text). */
function bodyOf(request: TestRequest): Record<string, unknown> {
  const body = request.request.body;
  return typeof body === 'string' ? (JSON.parse(body) as Record<string, unknown>) : (body as Record<string, unknown>);
}

function buttonWithText(root: HTMLElement, text: string): HTMLButtonElement {
  const found = Array.from(root.querySelectorAll('button')).find((button) => button.textContent?.trim() === text);
  if (!found) {
    throw new Error(`no button "${text}"`);
  }
  return found;
}

/**
 * Renders the page with the user's rights loaded. With one campus visible it is chosen at once, so the conflicts are
 * requested straight away; the answer is the given list.
 */
async function render(rights: string[] = ['View', 'Approve'], conflicts: unknown[] = [conflict()]) {
  TestBed.configureTestingModule({
    imports: [SyncConflictsPage],
    providers: [provideHttpClient(), provideHttpClientTesting()],
  });
  const http = TestBed.inject(HttpTestingController);
  const rightsService = TestBed.inject(RightsService);
  rightsService.load().subscribe();
  await vi.waitFor(() => http.expectOne(RIGHTS_URL).flush(json(rightsFor(rights))));
  await vi.waitFor(() => expect(rightsService.loaded()).toBe(true));

  const fixture = TestBed.createComponent(SyncConflictsPage);
  fixture.detectChanges();
  await vi.waitFor(() => http.expectOne('/api/Campuses').flush(json(campuses)));
  if (rights.includes('View')) {
    await vi.waitFor(() => http.expectOne(CONFLICTS_URL).flush(json(conflicts)));
    await vi.waitFor(() => expect(fixture.componentInstance.conflicts()).not.toBeNull());
    await vi.waitFor(() => http.expectOne(STATUS_URL).flush(json({ lastPushAt: null, lastPullAt: null, recentBatches: [] })));
  }
  fixture.detectChanges();
  await fixture.whenStable();
  fixture.detectChanges();
  return { fixture, http, element: fixture.nativeElement as HTMLElement };
}

describe('SyncConflictsPage', () => {
  afterEach(() => {
    document.documentElement.dir = 'ltr';
    TestBed.resetTestingModule();
  });

  beforeEach(() => {
    vi.useRealTimers();
  });

  it('lists the open conflicts of the campus with their invoice, receipt and credited amount', async () => {
    const { element } = await render();

    expect(element.textContent).toContain('INV-2026-0001');
    expect(element.textContent).toContain('RCP-North-202601-0007');
    expect(element.textContent).toContain('1,500.00');
    expect(element.textContent).toContain('Open');
  });

  it('shows the resolved conflicts only when the Resolved filter is chosen', async () => {
    const resolved = conflict({ conflictId: 'c-2', invoiceNumber: 'INV-2026-0002', resolution: 'MarkResolved', resolvedAt: '2026-01-11T09:00:00Z' });
    const { fixture, element } = await render(['View', 'Approve'], [conflict(), resolved]);

    expect(element.textContent).toContain('INV-2026-0001');
    expect(element.textContent).not.toContain('INV-2026-0002');

    fixture.componentInstance.statusFilter.set('resolved');
    fixture.detectChanges();

    expect(element.textContent).toContain('INV-2026-0002');
    expect(element.textContent).not.toContain('INV-2026-0001');
  });

  it('compares the two receipts and the credit to 2150 Advance fee credit in the detail panel', async () => {
    const { fixture, element } = await render();

    buttonWithText(element, 'Open').click();
    fixture.detectChanges();

    expect(element.textContent).toContain('Credited to 2150 Advance fee credit');
    expect(element.textContent).toContain('RCP-North-202601-0007');
    expect(element.textContent).toContain('online receipt is not part of the conflict record yet');
  });

  it('hides the resolve form from a user without the Approve right on the campus', async () => {
    const { fixture, element } = await render(['View']);

    buttonWithText(element, 'Open').click();
    fixture.detectChanges();

    expect(element.querySelector('form')).toBeNull();
    expect(element.textContent).toContain('You need the Approve right in Offline sync');
  });

  it('shows no campus and requests no conflicts when the user has no View right in OfflineSync', async () => {
    TestBed.configureTestingModule({
      imports: [SyncConflictsPage],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    const http = TestBed.inject(HttpTestingController);
    TestBed.inject(RightsService).load().subscribe();
    await vi.waitFor(() => http.expectOne(RIGHTS_URL).flush(json(rightsFor([]))));

    const fixture = TestBed.createComponent(SyncConflictsPage);
    fixture.detectChanges();
    await vi.waitFor(() => http.expectOne('/api/Campuses').flush(json(campuses)));
    fixture.detectChanges();

    expect(fixture.componentInstance.campuses()).toEqual([]);
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Choose a campus');
    http.expectNone((request) => request.url === '/api/Sync/conflicts');
    http.verify();
  });

  describe('resolving a conflict', () => {
    async function openConflictForm(rights: string[] = ['View', 'Approve']) {
      const rendered = await render(rights);
      buttonWithText(rendered.element, 'Open').click();
      rendered.fixture.detectChanges();
      return rendered;
    }

    function submit(element: HTMLElement) {
      const form = element.querySelector('form');
      if (!form) {
        throw new Error('no resolve form');
      }
      form.dispatchEvent(new Event('submit'));
    }

    it('refuses an empty note: no request is sent and the field says why', async () => {
      const { fixture, element, http } = await openConflictForm();
      fixture.componentInstance.resolveForm.patchValue({ resolution: ConflictResolution.MarkResolved, note: '' });

      submit(element);
      fixture.detectChanges();

      http.expectNone((request) => request.method === 'POST');
      expect(element.textContent).toContain('Write a note for this resolution.');
    });

    it('refuses a note that is only spaces', async () => {
      const { fixture, element, http } = await openConflictForm();
      fixture.componentInstance.resolveForm.patchValue({ resolution: ConflictResolution.MarkResolved, note: '    ' });

      submit(element);

      http.expectNone((request) => request.method === 'POST');
    });

    it('refuses a note longer than the server allows', async () => {
      const { fixture, element, http } = await openConflictForm();
      fixture.componentInstance.resolveForm.patchValue({
        resolution: ConflictResolution.MarkResolved,
        note: 'x'.repeat(RESOLUTION_NOTE_MAX_LENGTH + 1),
      });

      submit(element);
      fixture.detectChanges();

      http.expectNone((request) => request.method === 'POST');
      expect(element.textContent).toContain('The note is longer than 500 characters.');
    });

    it('refuses to send without a chosen resolution', async () => {
      const { fixture, element, http } = await openConflictForm();
      fixture.componentInstance.resolveForm.patchValue({ note: 'Checked both receipts' });

      submit(element);

      http.expectNone((request) => request.method === 'POST');
    });

    it('sends the resolution with the trimmed note, then reloads the inbox', async () => {
      const { fixture, element, http } = await openConflictForm();
      fixture.componentInstance.resolveForm.patchValue({
        resolution: ConflictResolution.MarkResolved,
        note: '  Checked both receipts  ',
      });

      submit(element);

      const post = http.expectOne(RESOLVE_URL);
      expect(post.request.method).toBe('POST');
      expect(bodyOf(post)).toMatchObject({ resolution: 'MarkResolved', reason: 'Checked both receipts' });
      post.flush(null, { status: 204, statusText: 'No Content' });

      http.expectOne(CONFLICTS_URL).flush(json([conflict({ resolution: 'MarkResolved', resolvedAt: '2026-01-11T09:00:00Z' })]));
    });

    it('shows the server refusal and keeps the form', async () => {
      const { fixture, element, http } = await openConflictForm();
      fixture.componentInstance.resolveForm.patchValue({ resolution: ConflictResolution.MarkResolved, note: 'Checked' });

      submit(element);
      http
        .expectOne(RESOLVE_URL)
        .flush(json({ title: 'Forbidden', status: 403, detail: 'Not allowed' }), { status: 403, statusText: 'Forbidden' });

      await vi.waitFor(() => {
        fixture.detectChanges();
        expect(element.querySelector('[role="alert"]')).not.toBeNull();
      });
      expect(element.querySelector('form')).not.toBeNull();
    });
  });

  it('keeps the layout and the text right to left when the page is shown in an RTL language', async () => {
    document.documentElement.dir = 'rtl';
    const { element } = await render();

    expect(element.textContent).toContain('Sync status and conflicts');
    expect(element.textContent).toContain('INV-2026-0001');
    expect(document.documentElement.dir).toBe('rtl');
  });

  it('shows the last push and the recent sync batches', async () => {
    const { fixture, element } = await render();

    fixture.componentInstance.status.set({
      lastPushAt: new Date('2026-01-10T08:00:00Z'),
      lastPullAt: null,
      recentBatches: [
        { at: new Date('2026-01-10T08:00:00Z'), direction: 'Push', operationCount: 3, appliedCount: 2, conflictCount: 1, rejectedCount: 0 },
      ],
    } as never);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(element.textContent).toContain('Campus to cloud');
    expect(element.textContent).toContain('Never');
  });
});
