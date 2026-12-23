import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { BARCODE_MAX_LENGTH, REASON_MAX_LENGTH, parseBarcodes } from './library.logic';
import { LibraryPage } from './library.page';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });
const CATALOG_URL = '/api/Library/catalog?campusId=campus-1';
const RULES_URL = '/api/Library/settings';
const DEFAULT_RULES = { maxStudentLoans: 2, maxStaffLoans: 5, loanDays: 14, dailyFine: 1, fineCap: 20 };

const catalog = {
  books: [{ id: 'book-1', campusId: 'campus-1', isbn: null, title: 'Dune', author: 'Herbert', category: 'Fiction', shelfLocation: 'A-1', copies: 2, availableCopies: 1 }],
  openLoans: [
    {
      id: 'loan-1',
      campusId: 'campus-1',
      barcode: 'DUNE-1',
      title: 'Dune',
      borrowerName: 'Zain Ali',
      borrowerType: 'Student',
      issueDate: '2026-12-01',
      dueDate: '2026-12-15',
      overdueDays: 2,
      accruedFine: 2,
    },
  ],
};

describe('LibraryPage (integration)', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<LibraryPage>;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [LibraryPage],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(LibraryPage);
  });

  afterEach(() => http.verify());

  it('shows the catalogue and the open loans with the fine so far', async () => {
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'North' }]));
    http.expectOne(RULES_URL).flush(json(DEFAULT_RULES));
    await vi.waitFor(() => expect(fixture.componentInstance.campusId()).toBe('campus-1'));
    http.expectOne(CATALOG_URL).flush(json(catalog));

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Dune');
      expect(element.textContent).toContain('DUNE-1');
      expect(element.textContent).toContain('Zain Ali');
    });
  });

  it('splits the typed barcodes and refuses a barcode longer than the server limit before any request', async () => {
    expect(parseBarcodes(' A-1, A-2 \n\n A-3 ')).toEqual(['A-1', 'A-2', 'A-3']);

    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'North' }]));
    http.expectOne(RULES_URL).flush(json(DEFAULT_RULES));
    await vi.waitFor(() => expect(fixture.componentInstance.campusId()).toBe('campus-1'));
    http.expectOne(CATALOG_URL).flush(json({ books: [], openLoans: [] }));

    const page = fixture.componentInstance;
    page.returnForm.controls.barcode.setValue('X'.repeat(BARCODE_MAX_LENGTH + 1));
    expect(page.returnForm.controls.barcode.hasError('maxlength')).toBe(true);
    page.returnCopy();
    http.expectNone((request) => request.method === 'POST');
  });

  it('refuses a negative replacement cost before any request and sends the entered cost', async () => {
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'North' }]));
    http.expectOne(RULES_URL).flush(json(DEFAULT_RULES));
    await vi.waitFor(() => expect(fixture.componentInstance.campusId()).toBe('campus-1'));
    http.expectOne(CATALOG_URL).flush(json({ books: [], openLoans: [] }));

    const page = fixture.componentInstance;
    page.addForm.setValue({ title: 'Dune', author: 'Herbert', category: 'Fiction', shelfLocation: '', replacementCost: -1, barcodes: 'DUNE-1' });
    expect(page.addForm.controls.replacementCost.hasError('min')).toBe(true);
    page.addBook();
    http.expectNone((request) => request.method === 'POST');

    page.addForm.controls.replacementCost.setValue(12.5);
    page.addBook();
    const sent = http.expectOne((request) => request.method === 'POST' && request.url === '/api/Library/books');
    expect(JSON.parse(String(sent.request.body)).replacementCost).toBe(12.5);
    sent.flush(json({ id: 'book-2' }));
    // The reply is read asynchronously, then the toast shows and the catalogue reloads; wait for that before the test ends.
    await vi.waitFor(() => http.expectOne(CATALOG_URL).flush(json({ books: [], openLoans: [] })));
  });
  it('marks the fine of a returned copy as paid, and refuses an empty barcode before any request', async () => {
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'North' }]));
    http.expectOne(RULES_URL).flush(json(DEFAULT_RULES));
    await vi.waitFor(() => expect(fixture.componentInstance.campusId()).toBe('campus-1'));
    http.expectOne(CATALOG_URL).flush(json({ books: [], openLoans: [] }));

    const page = fixture.componentInstance;
    page.settleFine();
    http.expectNone((request) => request.method === 'POST');

    page.settleForm.controls.barcode.setValue('BK-300');
    page.settleFine();
    const sent = http.expectOne((request) => request.method === 'POST' && request.url === '/api/Library/loans/fine/settle');
    expect(JSON.parse(String(sent.request.body)).barcode).toBe('BK-300');
    sent.flush(json(5));
    // The reply is read asynchronously, then the catalogue reloads.
    await vi.waitFor(() => http.expectOne(CATALOG_URL).flush(json({ books: [], openLoans: [] })));
  });
  it('shows the school rules, refuses a negative fine before any request, and sends the changed rules', async () => {
    fixture.detectChanges();
    http.expectOne(RULES_URL).flush(json(DEFAULT_RULES));
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'North' }]));
    await vi.waitFor(() => expect(fixture.componentInstance.campusId()).toBe('campus-1'));
    http.expectOne(CATALOG_URL).flush(json({ books: [], openLoans: [] }));

    const page = fixture.componentInstance;
    expect(page.rulesForm.controls.loanDays.value).toBe(14);

    page.rulesForm.controls.dailyFine.setValue(-1);
    page.saveRules();
    http.expectNone((request) => request.method === 'PUT');

    page.rulesForm.controls.dailyFine.setValue(2);
    page.rulesForm.controls.loanDays.setValue(7);
    page.saveRules();
    const sent = http.expectOne((request) => request.method === 'PUT' && request.url === RULES_URL);
    const body = JSON.parse(String(sent.request.body));
    expect(body.loanDays).toBe(7);
    expect(body.dailyFine).toBe(2);
    sent.flush(null);
  });

  it('refuses a lost loan without a reason before any request, and sends the write-off with the reason', async () => {
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'North' }]));
    http.expectOne(RULES_URL).flush(json(DEFAULT_RULES));
    await vi.waitFor(() => expect(fixture.componentInstance.campusId()).toBe('campus-1'));
    http.expectOne(CATALOG_URL).flush(json({ books: [], openLoans: [] }));

    const page = fixture.componentInstance;
    page.lostForm.controls.barcode.setValue('DUNE-1');
    page.lostForm.controls.reason.setValue('   ');
    expect(page.lostForm.controls.reason.hasError('pattern')).toBe(true);
    page.closeLostLoan();
    http.expectNone((request) => request.method === 'POST');

    page.lostForm.controls.reason.setValue('Borrower reported it lost');
    page.closeLostLoan();
    const sent = http.expectOne((request) => request.method === 'POST' && request.url === '/api/Library/loans/lost');
    const body = JSON.parse(String(sent.request.body));
    expect(body.barcode).toBe('DUNE-1');
    expect(body.reason).toBe('Borrower reported it lost');
    sent.flush(json(12));
    await vi.waitFor(() => http.expectOne(CATALOG_URL).flush(json({ books: [], openLoans: [] })));
  });

  it('refuses a reason longer than the server limit before any request', async () => {
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'North' }]));
    http.expectOne(RULES_URL).flush(json(DEFAULT_RULES));
    await vi.waitFor(() => expect(fixture.componentInstance.campusId()).toBe('campus-1'));
    http.expectOne(CATALOG_URL).flush(json({ books: [], openLoans: [] }));

    const page = fixture.componentInstance;
    page.lostForm.controls.barcode.setValue('DUNE-1');
    page.lostForm.controls.reason.setValue('x'.repeat(REASON_MAX_LENGTH + 1));
    expect(page.lostForm.controls.reason.hasError('maxlength')).toBe(true);
    page.closeLostLoan();
    http.expectNone((request) => request.method === 'POST');
  });
});
