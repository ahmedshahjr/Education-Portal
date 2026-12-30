import { HttpTestingController, TestRequest } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { buttonWithText } from '../../shared/testing/http-test-helpers';
import { AccessRight } from '../../web-api-client';
import { ALL_RIGHTS, financeProviders, openedDialog } from '../finance-shared/finance-test-helpers';
import { BankReconciliationPage } from './bank-reconciliation.page';

const json = (body: unknown) =>
  new Blob([JSON.stringify(body)], { type: 'application/json' });

/** Waits for a request to leave the page, then takes it so that it is answered once. */
async function requestsTo(
  http: HttpTestingController,
  prefix: string,
): Promise<TestRequest[]> {
  let found: TestRequest[] = [];
  await vi.waitFor(() => {
    found = http.match((r) => r.url.startsWith(prefix));
    expect(found.length).toBeGreaterThan(0);
  });
  return found;
}

describe('BankReconciliationPage', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<BankReconciliationPage>;

  beforeEach(() => createPage());

  function createPage(rights: readonly AccessRight[] = ALL_RIGHTS): void {
    TestBed.resetTestingModule();
    TestBed.configureTestingModule({ providers: financeProviders(rights) });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(BankReconciliationPage);
    fixture.detectChanges();
    http
      .match((r) => r.url.startsWith('/api/Campuses'))
      .forEach((r) => r.flush(json([])));
  }

  afterEach(() => {
    http.verify();
    document.querySelectorAll('.cdk-overlay-container').forEach((overlay) => overlay.remove());
  });

  it('shows a drift and says it is not reconciled', async () => {
    const page = fixture.componentInstance;
    page['checkForm'].patchValue({ asAt: new Date(2026, 11, 31) });
    page['check']();

    const pending = await requestsTo(http, '/api/Accounting/reconciliation');
    pending.forEach((r) =>
      r.flush(
        json({
          bookedPayouts: 300,
          recordedPayouts: 200,
          drift: 100,
          reconciled: false,
        }),
      ),
    );

    await vi.waitFor(() => {
      fixture.detectChanges();
      const text = fixture.nativeElement.textContent as string;
      expect(text).toContain('100.00');
      expect(text).toContain('Not reconciled');
      expect(text).toContain('Discrepancy');
      expect(text).toContain('All campuses');
      expect(text).toContain('1102');
    });
  });

  it('opens the payout dialog on the campus being checked', async () => {
    fixture.componentInstance['checkForm'].patchValue({ campusId: 'c-1' });

    buttonWithText(fixture.nativeElement, 'Record a payout')!.click();
    const dialog = await openedDialog(fixture);

    expect(dialog.form.get('campusId')?.value).toBe('c-1');
  });

  it('offers no payout to a person without the Create right', () => {
    createPage([AccessRight.View]);

    expect(buttonWithText(fixture.nativeElement, 'Check reconciliation')).toBeDefined();
    expect(buttonWithText(fixture.nativeElement, 'Record a payout')).toBeUndefined();
  });

  it('asks for the day instead of failing silently', async () => {
    fixture.componentInstance['check']();

    await vi.waitFor(() => {
      fixture.detectChanges();
      const error = fixture.nativeElement.querySelector('mat-error') as HTMLElement | null;
      expect(error?.textContent).toContain('Choose a date.');
    });
    http.expectNone((r) => r.url.startsWith('/api/Accounting/reconciliation'));
  });
});
