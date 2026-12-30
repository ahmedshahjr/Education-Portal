import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting, TestRequest } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap } from '@angular/router';
import { answerYes, closeDialogs } from '../../shared/testing/confirm-question';
import { openedDialog, typeInto } from '../../shared/testing/render-dialog';
import { settle } from '../../shared/testing/http-test-helpers';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { RightsService } from '../../core/rights/rights.service';
import { API_BASE_URL, ExitClearanceStatus } from '../../web-api-client';
import { ExitClearancesPage } from './exit-clearances.page';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });
const CAMPUS = 'campus-1';
const EXIT = 'exit-1';

const CLEARED = { cleared: true, clearedAt: '2026-12-18T00:00:00Z', remarks: null };
const PENDING = { cleared: false, clearedAt: null, remarks: null };

function exit(overrides: Partial<Record<string, unknown>> = {}) {
  return {
    id: EXIT,
    staffId: 'person-1',
    staffName: 'Ali Khan',
    campusId: CAMPUS,
    type: 'Resignation',
    exitDate: '2026-12-31',
    status: 'InProgress',
    library: PENDING,
    inventory: CLEARED,
    loans: CLEARED,
    completedAt: null,
    ...overrides,
  };
}

/** The signed-in user's rights in the HR & Payroll module, on every campus. */
function rights(...grants: string[]) {
  return {
    modules: [
      {
        module: 'HrPayroll',
        rights: grants.map((right) => ({ right, allCampuses: true, campusIds: [] })),
      },
    ],
    isParent: false,
  };
}

async function render(grants: string[], exits: unknown[] = [exit()], query: Record<string, string> = {}) {
  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      { provide: API_BASE_URL, useValue: '' },
      { provide: ActivatedRoute, useValue: { snapshot: { queryParamMap: convertToParamMap(query) } } },
    ],
  });
  TestBed.inject(RightsService).load().subscribe();
  const http = TestBed.inject(HttpTestingController);
  http.expectOne('/api/Users/me/rights').flush(json(rights(...grants)));
  await new Promise((resolve) => setTimeout(resolve, 20));
  const fixture = TestBed.createComponent(ExitClearancesPage);
  fixture.detectChanges();
  http.expectOne('/api/Campuses').flush(json([{ id: CAMPUS, name: 'Main campus' }]));
  http.expectOne((r) => r.url.startsWith('/api/UserDetails')).flush(json([
    { id: 'person-1', firstName: 'Ali', lastName: 'Khan', userType: 'Teacher' },
    { id: 'student-1', firstName: 'Sara', lastName: 'Ahmed', userType: 'Student' },
  ]));
  http.expectOne((r) => r.url.startsWith('/api/ExitClearances')).flush(json(exits));
  await settle(fixture);
  return { fixture, http, element: fixture.nativeElement as HTMLElement };
}


function buttonWithText(element: HTMLElement, text: string): HTMLButtonElement | undefined {
  return Array.from(element.querySelectorAll<HTMLButtonElement>('button')).find((b) => b.textContent?.trim() === text);
}

describe('ExitClearancesPage (integration)', () => {
  beforeEach(() => {
    TestBed.resetTestingModule();
  });
  afterEach(closeDialogs);

  it('shows each department with its sign-off state and the exit status', async () => {
    const { element } = await render(['View', 'Approve']);

    expect(element.textContent).toContain('Ali Khan');
    expect(element.textContent).toContain('In progress');
    expect(element.textContent).toContain('Library');
    expect(buttonWithText(element, 'Sign off')).toBeDefined();
    expect(element.querySelectorAll('.mm-exit__cleared').length).toBe(2);
  });

  it('offers to complete the exit only once all three departments have cleared', async () => {
    const cleared = exit({ library: CLEARED, status: 'Cleared' });
    const { element } = await render(['View', 'Approve'], [cleared]);

    expect(buttonWithText(element, 'Complete exit')).toBeDefined();
    expect(buttonWithText(element, 'Sign off')).toBeUndefined();
  });

  it('shows the principal\'s completion disabled until all three departments have cleared', async () => {
    const { element } = await render(['View', 'Approve'], [exit()]);

    expect(buttonWithText(element, 'Complete exit')?.disabled).toBe(true);
  });

  it('shows when each department cleared and the remarks it was signed off with', async () => {
    const signed = exit({ library: { cleared: true, clearedAt: '2026-12-18T00:00:00Z', remarks: 'Books returned' } });
    const { element } = await render(['View'], [signed]);

    expect(element.textContent).toContain('Books returned');
    expect(element.querySelectorAll('.mm-exit__cleared').length).toBe(3);
  });

  it('filters the exits by status and by the exit date range', async () => {
    const open = exit({ id: 'exit-1', staffName: 'Ali Khan', exitDate: '2026-12-31', status: 'InProgress' });
    const done = exit({ id: 'exit-2', staffName: 'Omar Ali', exitDate: '2026-06-30', status: 'Completed', library: CLEARED, loans: CLEARED });
    const { fixture, element } = await render(['View'], [open, done]);
    expect(element.textContent).toContain('Omar Ali');

    fixture.componentInstance['selectedStatus'].set(ExitClearanceStatus.Completed);
    fixture.detectChanges();
    await settle(fixture);
    expect(element.textContent).toContain('Omar Ali');
    expect(element.textContent).not.toContain('Ali Khan');

    fixture.componentInstance['selectedStatus'].set(null);
    fixture.componentInstance['fromDate'].set(new Date(2026, 6, 1));
    fixture.detectChanges();
    await settle(fixture);
    expect(element.textContent).toContain('Ali Khan');
    expect(element.textContent).not.toContain('Omar Ali');
  });

  it('hides sign-off and completion from a user without the Approve right', async () => {
    const cleared = exit({ library: CLEARED, status: 'Cleared' });
    const { element } = await render(['View'], [cleared]);

    expect(buttonWithText(element, 'Sign off')).toBeUndefined();
    expect(buttonWithText(element, 'Complete exit')).toBeUndefined();
  });

  it('hides the start button from a user without the Create right', async () => {
    const { element } = await render(['View']);

    expect(buttonWithText(element, 'Start an exit')).toBeUndefined();
  });

  it('asks before a department sign-off, then sends it for the exit it names', async () => {
    const { element, http } = await render(['View', 'Approve']);

    buttonWithText(element, 'Sign off')!.click();
    http.expectNone(`/api/ExitClearances/${EXIT}/departments`);
    await answerYes('Ali Khan · Library');

    const request = await vi.waitFor(() => http.expectOne(`/api/ExitClearances/${EXIT}/departments`));
    expect(request.request.method).toBe('POST');
    expect(bodyOf(request).department).toBe('Library');
    request.flush(null, { status: 204, statusText: 'No Content' });
  });

  it('offers the No-Dues certificate once the exit has cleared', async () => {
    const cleared = exit({ library: CLEARED, inventory: CLEARED, loans: CLEARED, status: 'Cleared' });
    const { element } = await render(['View'], [cleared]);

    expect(buttonWithText(element, 'Download No-Dues certificate')).toBeDefined();
  });

  it('hides the No-Dues certificate while the exit is still in progress', async () => {
    const { element } = await render(['View']);

    expect(buttonWithText(element, 'Download No-Dues certificate')).toBeUndefined();
  });

  it('asks the server for the certificate of the exit and saves the PDF it returns', async () => {
    const cleared = exit({ library: CLEARED, inventory: CLEARED, loans: CLEARED, status: 'Cleared' });
    const { element, http } = await render(['View'], [cleared]);
    const createUrl = vi.spyOn(URL, 'createObjectURL').mockReturnValue('blob:certificate');
    const revokeUrl = vi.spyOn(URL, 'revokeObjectURL').mockImplementation(() => undefined);
    const click = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => undefined);

    buttonWithText(element, 'Download No-Dues certificate')!.click();

    const request = http.expectOne(`/api/ExitClearances/${EXIT}/no-dues-certificate`);
    expect(request.request.method).toBe('GET');
    request.flush(new Blob(['%PDF-1.4'], { type: 'application/pdf' }), { headers: { 'Content-Type': 'application/pdf' } });
    await new Promise((resolve) => setTimeout(resolve, 20));

    expect(createUrl).toHaveBeenCalledOnce();
    expect(click).toHaveBeenCalledOnce();
    expect(revokeUrl).toHaveBeenCalledWith('blob:certificate');
    createUrl.mockRestore();
    revokeUrl.mockRestore();
    click.mockRestore();
    });

  it('offers to re-check the automatic departments while the exit is in progress', async () => {
    const { element } = await render(['View', 'Create']);

    expect(buttonWithText(element, 'Re-check automatic departments')).toBeDefined();
  });

  it('hides the re-check from a user without the Create right', async () => {
    const { element } = await render(['View', 'Approve']);

    expect(buttonWithText(element, 'Re-check automatic departments')).toBeUndefined();
  });

  it('sends the re-check to the server for the exit it names', async () => {
    const { element, http } = await render(['View', 'Create']);

    buttonWithText(element, 'Re-check automatic departments')!.click();

    const request = http.expectOne(`/api/ExitClearances/${EXIT}/recheck`);
    expect(request.request.method).toBe('POST');
    request.flush(null, { status: 204, statusText: 'No Content' });
  });

  it('asks before the exit is completed, then sends it', async () => {
    const { element, http } = await render(['View', 'Approve'], [exit({ library: CLEARED, status: 'Cleared' })]);

    buttonWithText(element, 'Complete exit')!.click();
    http.expectNone(`/api/ExitClearances/${EXIT}/complete`);
    await answerYes('Ali Khan');

    const request = await vi.waitFor(() => http.expectOne(`/api/ExitClearances/${EXIT}/complete`));
    expect(request.request.method).toBe('POST');
    request.flush(null, { status: 204, statusText: 'No Content' });
  });

  it('opens the start dialog with the staff to choose from, never a student', async () => {
    const { element, http } = await render(['View', 'Create']);

    buttonWithText(element, 'Start an exit')!.click();
    const dialog = await openedDialog('app-exit-start-dialog');
    dialog.querySelector<HTMLElement>('mat-select[formcontrolname="staffId"]')!.click();
    await vi.waitFor(() => expect(document.querySelector('mat-option')).not.toBeNull());

    const people = [...document.querySelectorAll('mat-option')].map((option) => option.textContent?.trim());
    expect(people).toEqual(['Ali Khan']);
    http.expectNone((r) => r.method === 'POST');
  });

  it('starts with the person and campus the staff directory named in the URL', async () => {
    const { http } = await render(['View', 'Create'], [], { staffId: 'person-1', campusId: CAMPUS });

    const dialog = await openedDialog('app-exit-start-dialog');
    typeInto(dialog, 'exitDate', '12/31/2026');
    typeInto(dialog, 'reason', ' Moving abroad ');
    dialog.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();

    const request = http.expectOne({ method: 'POST', url: '/api/ExitClearances' });
    expect(bodyOf(request)).toEqual({ campusId: CAMPUS, staffId: 'person-1', type: 'Resignation', exitDate: '2026-12-31', reason: 'Moving abroad' });
    request.flush(json(EXIT));
    await vi.waitFor(() => http.expectOne((r) => r.method === 'GET' && r.url.startsWith('/api/ExitClearances')).flush(json([exit()])));
  });

  it('does not open the start dialog from the URL for a user without the Create right', async () => {
    await render(['View'], [], { staffId: 'person-1', campusId: CAMPUS });

    expect(document.querySelector('app-exit-start-dialog')).toBeNull();
  });

  it('shows the load error when the exits cannot be read', async () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
    });
    TestBed.inject(RightsService).load().subscribe();
    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/api/Users/me/rights').flush(json(rights('View')));
    const fixture = TestBed.createComponent(ExitClearancesPage);
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([]));
    http.expectOne((r) => r.url.startsWith('/api/UserDetails')).flush(json([]));
    http.expectOne((r) => r.url.startsWith('/api/ExitClearances')).flush(
      json({ type: 'about:blank', title: 'Staff exits are not available', status: 403 }),
      { status: 403, statusText: 'Forbidden' },
    );
    await settle(fixture);

    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Staff exits could not be loaded');
  });
});

function bodyOf(request: TestRequest): Record<string, unknown> {
  return JSON.parse(String(request.request.body ?? '{}')) as Record<string, unknown>;
}
