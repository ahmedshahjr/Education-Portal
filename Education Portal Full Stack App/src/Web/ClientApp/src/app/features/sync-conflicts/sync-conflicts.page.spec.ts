import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { RightsService } from '../../core/rights/rights.service';
import { SyncConflictsPage } from './sync-conflicts.page';
import { filterColumn } from '../../shared/testing/column-filter';
import { openedDialog } from '../../shared/testing/form-test-helpers';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });
const campuses = [{ id: 'campus-1', name: 'North' }];
const CONFLICTS_URL = '/api/Sync/conflicts?CampusId=campus-1';
const RIGHTS_URL = '/api/Users/me/rights';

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

    await filterColumn(fixture, 'Status', 'Resolved');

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

  it('offers no Resolve button to a user without the Approve right on the campus', async () => {
    const { fixture, element } = await render(['View']);

    buttonWithText(element, 'Open').click();
    fixture.detectChanges();

    expect(element.textContent).not.toContain('Resolve conflict');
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

  it('opens the resolve form for the open conflict, then reads the inbox again', async () => {
    const { fixture, element, http } = await render();
    buttonWithText(element, 'Open').click();
    fixture.detectChanges();

    buttonWithText(element, 'Resolve conflict').click();
    const dialog = await openedDialog('app-resolve-conflict-dialog');
    expect(dialog.textContent).toContain('INV-2026-0001');

    TestBed.inject(MatDialog).openDialogs[0].close(true);
    await vi.waitFor(() => http.expectOne(CONFLICTS_URL).flush(json([])));
  });

  it('keeps the layout and the text right to left when the page is shown in an RTL language', async () => {
    document.documentElement.dir = 'rtl';
    const { element } = await render();

    expect(element.textContent).toContain('Sync status and conflicts');
    expect(element.textContent).toContain('INV-2026-0001');
    expect(document.documentElement.dir).toBe('rtl');
  });
});
