import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { MODULE_CODES, ModulesService } from '../../core/modules/modules.service';
import { FeeHeadsPage } from './fee-heads.page';
import { FEE_HEAD_CODE_MAX_LENGTH } from './fee-heads.logic';
import { buttonByText } from './fee-test-helpers';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const tuition = { id: 'head-1', code: 'TUITION', name: 'Tuition', taxClassification: 'ZeroRated', isActive: true };

/** Renders the fee heads page with one tuition head, and waits until the table shows it. */

/** The fee heads page also reads the posting accounts it can link a head to (EDP-39). */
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
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
    TestBed.inject(ModulesService).set([MODULE_CODES.accounting]);
    fixture = TestBed.createComponent(FeeHeadsPage);
  });

  afterEach(() => http.verify());

  /** Renders the page with the given heads and waits until the table shows the first one. */
  async function loadHeads(rows: object[]): Promise<HTMLElement> {
    fixture.detectChanges();
    http.expectOne('/api/FeeHeads').flush(json(rows));
    flushAccounts(http);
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
    flushAccounts(http);

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('TUITION');
      expect(element.textContent).toContain('Zero-rated');
    });
  });

  it('refuses a code longer than the server limit before any request is sent', async () => {
    fixture.detectChanges();
    http.expectOne('/api/FeeHeads').flush(json([]));
    flushAccounts(http);

    const page = fixture.componentInstance;
    page.form.controls.code.setValue('X'.repeat(FEE_HEAD_CODE_MAX_LENGTH + 1));
    page.form.controls.name.setValue('Lab');
    page.add();

    expect(page.form.controls.code.invalid).toBe(true);
    http.expectNone('/api/FeeHeads');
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

  it('edits the name of a fee head and keeps its code', async () => {
    const element = await loadHeads([tuition]);

    buttonByText(element, 'Edit')!.click();
    fixture.detectChanges();
    fixture.componentInstance.form.controls.name.setValue('Tuition fee');
    buttonByText(element, 'Save changes')!.click();

    const update = http.expectOne('/api/FeeHeads/head-1');
    expect(JSON.parse(update.request.body as string)).toEqual(expect.objectContaining({ name: 'Tuition fee', isActive: true }));
    update.flush(null);
    (await vi.waitFor(() => http.expectOne('/api/FeeHeads'))).flush(json([]));
  });

  it('links a new fee head to a posting account, and offers no system account', async () => {
    fixture.detectChanges();
    http.expectOne('/api/FeeHeads').flush(json([]));
    flushAccounts(http);
    const element = fixture.nativeElement as HTMLElement;
    fixture.componentInstance.form.patchValue({ code: 'TUITION', name: 'Tuition', ledgerAccountId: 'account-1' });

    await vi.waitFor(() => expect(fixture.componentInstance.accounts().map((a) => a.code)).toEqual(['4100']));
    buttonByText(element, 'Add fee head')!.click();

    const create = http.expectOne((request) => request.method === 'POST' && request.url === '/api/FeeHeads');
    expect(JSON.parse(create.request.body as string)).toEqual(expect.objectContaining({ code: 'TUITION', ledgerAccountId: 'account-1' }));
    create.flush(null);
    (await vi.waitFor(() => http.expectOne('/api/FeeHeads'))).flush(json([]));
  });
});

describe('FeeHeadsPage without the Accounting module (integration)', () => {
  it('asks for no accounts and shows no error', () => {
    TestBed.configureTestingModule({
      imports: [FeeHeadsPage],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    const http = TestBed.inject(HttpTestingController);
    TestBed.inject(ModulesService).set([MODULE_CODES.fees]);

    TestBed.createComponent(FeeHeadsPage).detectChanges();
    http.expectOne('/api/FeeHeads').flush(json([tuition]));

    expect(http.match((request) => request.url === '/api/Accounting/accounts')).toHaveLength(0);
    http.verify();
  });
});
