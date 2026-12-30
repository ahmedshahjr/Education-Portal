import { HttpTestingController } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { AccessRight } from '../../web-api-client';
import { financeProviders, openedDialog } from '../finance-shared/finance-test-helpers';
import { MODULE_CODES, ModulesService } from '../../core/modules/modules.service';
import { FeeHeadsPage } from './fee-heads.page';
import { buttonByText } from './fee-test-helpers';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const tuition = { id: 'head-1', code: 'TUITION', name: 'Tuition', taxClassification: 'ZeroRated', isActive: true };

/** The form reads the posting accounts it can link a head to (EDP-39). */
const flushAccounts = (http: HttpTestingController) =>
  http
    .expectOne((request) => request.url === '/api/Accounting/accounts')
    .flush(
      new Blob(
        [
          JSON.stringify([
            { id: 'account-1', code: '4100', name: 'Fee income', isActive: true, isPostingLeaf: true, isSystemControl: false },
            { id: 'account-2', code: '1101', name: 'Cash', isActive: true, isPostingLeaf: true, isSystemControl: true },
          ]),
        ],
        { type: 'application/json' },
      ),
    );

describe('FeeHeadsPage (integration)', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<FeeHeadsPage>;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [FeeHeadsPage],
      providers: financeProviders(),
    });
    http = TestBed.inject(HttpTestingController);
    TestBed.inject(ModulesService).set([MODULE_CODES.accounting]);
    fixture = TestBed.createComponent(FeeHeadsPage);
  });

  afterEach(() => {
    http.verify();
    document.querySelectorAll('.cdk-overlay-container').forEach((overlay) => overlay.remove());
  });

  /** Renders the page with the given heads and waits until the table shows the first one. */
  async function loadHeads(rows: object[]): Promise<HTMLElement> {
    fixture.detectChanges();
    http.expectOne('/api/FeeHeads').flush(json(rows));
    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('TUITION');
    });
    return element;
  }

  it('shows the fee heads with their tax classification in words', async () => {
    fixture.detectChanges();
    http.expectOne('/api/FeeHeads').flush(json([tuition]));

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('TUITION');
      expect(element.textContent).toContain('Zero-rated');
    });
  });

  it('deactivates an active fee head without deleting it, then reloads the list', async () => {
    const element = await loadHeads([tuition]);

    buttonByText(element, 'Deactivate')!.click();

    const update = http.expectOne('/api/FeeHeads/head-1');
    expect(update.request.method).toBe('PUT');
    expect(JSON.parse(update.request.body as string)).toEqual(expect.objectContaining({ feeHeadId: 'head-1', isActive: false }));
    update.flush(null);
    (await vi.waitFor(() => http.expectOne('/api/FeeHeads'))).flush(json([{ ...tuition, isActive: false }]));
  });

  it('edits the name of a fee head in the dialog, then reloads the list', async () => {
    const element = await loadHeads([tuition]);

    element.querySelector<HTMLButtonElement>('button[aria-label="Edit Tuition"]')!.click();
    const dialog = await openedDialog(fixture);
    flushAccounts(http);
    dialog.form.patchValue({ name: 'Tuition fee' });
    dialog.submit();

    const update = http.expectOne('/api/FeeHeads/head-1');
    expect(JSON.parse(update.request.body as string)).toEqual(expect.objectContaining({ name: 'Tuition fee', isActive: true }));
    update.flush(null);
    (await vi.waitFor(() => http.expectOne('/api/FeeHeads'))).flush(json([]));
  });

  it('adds a fee head from the button above the list, then reloads the list', async () => {
    const element = await loadHeads([tuition]);

    buttonByText(element, 'Add fee head')!.click();
    const dialog = await openedDialog(fixture);
    flushAccounts(http);
    dialog.form.patchValue({ code: 'LAB', name: 'Laboratory' });
    dialog.submit();

    http.expectOne((request) => request.method === 'POST' && request.url === '/api/FeeHeads').flush(null);
    (await vi.waitFor(() => http.expectOne('/api/FeeHeads'))).flush(json([]));
  });
});

describe('FeeHeadsPage with the View right only (integration)', () => {
  it('lists the fee heads without add, edit or deactivate', async () => {
    TestBed.configureTestingModule({ imports: [FeeHeadsPage], providers: financeProviders([AccessRight.View]) });
    const http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(FeeHeadsPage);
    fixture.detectChanges();
    http.expectOne('/api/FeeHeads').flush(json([tuition]));

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('TUITION');
    });
    expect(buttonByText(element, 'Add fee head')).toBeUndefined();
    expect(buttonByText(element, 'Deactivate')).toBeUndefined();
    expect(element.querySelector('button[aria-label="Edit Tuition"]')).toBeNull();
  });
});
