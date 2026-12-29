import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { LibraryCopyStatus } from '../../web-api-client';
import { BARCODE_MAX_LENGTH, REASON_MAX_LENGTH, SEARCH_MAX_LENGTH, parseBarcodes } from './library.logic';
import { LibraryPage } from './library.page';

/** The query parameters of a request, read from its full URL (the client writes them into the URL). */
const query = (url: string) => new URL(url, 'http://localhost').searchParams;

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });
const CATALOG_URL = '/api/Library/catalog?campusId=campus-1';
const RULES_URL = '/api/Library/settings';
const DEFAULT_RULES = { maxStudentLoans: 2, maxStaffLoans: 5, loanDays: 14, dailyFine: 1, fineCap: 20 };

const catalog = {
  currencyCode: 'PKR',
  currencyDecimals: 2,
  books: [{ id: 'book-1', campusId: 'campus-1', isbn: '978-0441172719', title: 'Dune', author: 'Herbert', category: 'Fiction', shelfLocation: 'A-1', copies: 2, availableCopies: 1 }],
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
      status: 'Overdue',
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
    page.addForm.setValue({ isbn: '', title: 'Dune', author: 'Herbert', category: 'Fiction', shelfLocation: '', replacementCost: -1, barcodes: 'DUNE-1' });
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

  /** Opens the page on the campus with an empty catalogue, then returns the component. */
  const openCatalogue = async (body: unknown = { books: [], openLoans: [] }) => {
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'North' }]));
    http.expectOne(RULES_URL).flush(json(DEFAULT_RULES));
    await vi.waitFor(() => expect(fixture.componentInstance.campusId()).toBe('campus-1'));
    http.expectOne(CATALOG_URL).flush(json(body));
    return fixture.componentInstance;
  };

  it('sends the search and overdue filters after a pause, and leaves out the empty filters', async () => {
    const page = await openCatalogue({ ...catalog, categories: ['Fiction'] });

    page.filterForm.controls.search.setValue('  Dune ');
    page.filterForm.controls.overdueOnly.setValue(true);
    const sent = await vi.waitFor(() => http.expectOne((request) => request.url.startsWith('/api/Library/catalog') && query(request.urlWithParams).get('overdueOnly') === 'true'));
    expect(query(sent.request.urlWithParams).get('campusId')).toBe('campus-1');
    expect(query(sent.request.urlWithParams).get('search')).toBe('Dune');
    expect(query(sent.request.urlWithParams).has('category')).toBe(false);
    expect(query(sent.request.urlWithParams).has('copyStatus')).toBe(false);
    sent.flush(json(catalog));
  });

  it('sends the chosen category and copy status, and refuses a search over the server limit before any request', async () => {
    const page = await openCatalogue({ ...catalog, categories: ['Fiction', 'Science'] });

    page.filterForm.controls.category.setValue('Science');
    page.filterForm.controls.copyStatus.setValue(LibraryCopyStatus.Lost);
    const sent = await vi.waitFor(() => http.expectOne((request) => request.url.startsWith('/api/Library/catalog') && query(request.urlWithParams).get('copyStatus') === 'Lost'));
    expect(query(sent.request.urlWithParams).get('category')).toBe('Science');
    expect(query(sent.request.urlWithParams).has('overdueOnly')).toBe(false);
    sent.flush(json({ books: [], openLoans: [], categories: ['Fiction', 'Science'] }));

    page.filterForm.controls.search.setValue('x'.repeat(SEARCH_MAX_LENGTH + 1));
    expect(page.filterForm.controls.search.hasError('maxlength')).toBe(true);
    await new Promise((resolve) => setTimeout(resolve, 400));
    http.expectNone((request) => request.url.startsWith('/api/Library/catalog') && query(request.urlWithParams).has('search'));
  });

  it('opens a title from its row and shows its copies, current holder and circulation history', async () => {
    await openCatalogue(catalog);
    const element = fixture.nativeElement as HTMLElement;
    const detail = {
      id: 'book-1',
      campusId: 'campus-1',
      isbn: null,
      title: 'Dune',
      author: 'Herbert',
      category: 'Fiction',
      shelfLocation: 'A-1',
      replacementCost: 30,
      copies: [
        { id: 'copy-1', barcode: 'DUNE-1', status: 'Issued', holderName: 'Zain Ali', holderType: 'Student', dueDate: '2026-12-15', writeOffReason: null },
        { id: 'copy-2', barcode: 'DUNE-2', status: 'Available', holderName: null, holderType: null, dueDate: null, writeOffReason: null },
      ],
      history: [
        { id: 'loan-0', barcode: 'DUNE-2', borrowerName: 'Sara Khan', borrowerType: 'Student', issueDate: '2026-11-01', dueDate: '2026-11-15', returnDate: '2026-11-12', fineAmount: 0, lostOn: null },
        { id: 'loan-1', barcode: 'DUNE-1', borrowerName: 'Zain Ali', borrowerType: 'Student', issueDate: '2026-12-01', dueDate: '2026-12-15', returnDate: null, fineAmount: 0, lostOn: null },
      ],
      historyTruncated: false,
    };

    // The table draws its rows after the catalogue arrives; the title's row is clicked like a user would.
    await vi.waitFor(() => {
      fixture.detectChanges();
      const row = Array.from(element.querySelectorAll<HTMLTableRowElement>('tr.mm-data-table__row')).find((r) => r.textContent?.includes('Dune'));
      expect(row).toBeDefined();
      row?.querySelector('td')?.click();
    });
    http.expectOne('/api/Library/books/book-1').flush(json(detail));

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.querySelector('.library__detail')).not.toBeNull();
      expect(element.textContent).toContain('Zain Ali (Student)');
      expect(element.textContent).toContain('DUNE-2');
      expect(element.textContent).toContain('Circulation history');
      expect(element.textContent).toContain('On loan');
      expect(element.textContent).toContain('2026-11-12');
    });

    fixture.componentInstance.closeBook();
    fixture.detectChanges();
    expect(element.querySelector('.library__detail')).toBeNull();
  });

  it('shows the ISBN and the issue date of a loan, a status badge, and the replacement cost of a title', async () => {
    const page = await openCatalogue(catalog);
    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('978-0441172719');
      expect(element.textContent).toContain('2026-12-01');
      const badge = element.querySelector('.library__status--overdue');
      expect(badge?.textContent?.trim()).toBe('Overdue');
    });

    page.openBook(catalog.books[0]);
    http.expectOne('/api/Library/books/book-1').flush(
      json({ id: 'book-1', campusId: 'campus-1', isbn: '978-0441172719', title: 'Dune', author: 'Herbert', category: 'Fiction', shelfLocation: 'A-1', replacementCost: 30, copies: [], history: [], historyTruncated: false, currencyCode: 'PKR', currencyDecimals: 2 }),
    );
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Replacement cost per copy: PKR 30.00');
    });
  });

  it('shows a message when the title cannot be loaded', async () => {
    const page = await openCatalogue(catalog);
    const element = fixture.nativeElement as HTMLElement;
    // The catalogue reply is read asynchronously; wait for it so it does not reload the title opened below.
    await vi.waitFor(() => expect(page.catalog()).not.toBeNull());

    page.openBook(catalog.books[0]);
    http.expectOne('/api/Library/books/book-1').flush(json({ message: 'Not found' }), { status: 404, statusText: 'Not Found' });
    await new Promise((resolve) => setTimeout(resolve, 100));

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('The title could not be loaded');
    });
  });

  it('writes off a shelf copy, and clears the sent form without showing it as invalid', async () => {
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'North' }]));
    http.expectOne(RULES_URL).flush(json(DEFAULT_RULES));
    await vi.waitFor(() => expect(fixture.componentInstance.campusId()).toBe('campus-1'));
    http.expectOne(CATALOG_URL).flush(json({ books: [], openLoans: [] }));
    fixture.detectChanges();

    const page = fixture.componentInstance;
    page.writeOffCopy();
    http.expectNone((request) => request.method === 'POST');

    page.copyWriteOffForm.patchValue({ barcode: 'BK-9', reason: 'Water damage' });
    fixture.detectChanges();
    const forms = Array.from((fixture.nativeElement as HTMLElement).querySelectorAll('form'));
    const writeOff = forms.find((f) => f.textContent?.includes('Condition'))!;
    writeOff.dispatchEvent(new Event('submit'));
    const sent = http.expectOne((request) => request.method === 'POST' && request.url === '/api/Library/copies/write-off');
    expect(JSON.parse(String(sent.request.body))).toMatchObject({ barcode: 'BK-9', status: 'Damaged', reason: 'Water damage' });
    sent.flush(null, { status: 204, statusText: 'No Content' });
    await vi.waitFor(() => http.expectOne(CATALOG_URL).flush(json({ books: [], openLoans: [] })));
    fixture.detectChanges();

    expect(writeOff.querySelectorAll('.mat-form-field-invalid').length).toBe(0);
  });

  it('offers the students of the campus by name when the borrower list is opened', async () => {
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'North' }]));
    http.expectOne(RULES_URL).flush(json(DEFAULT_RULES));
    await vi.waitFor(() => expect(fixture.componentInstance.campusId()).toBe('campus-1'));
    http.expectOne(CATALOG_URL).flush(json({ books: [], openLoans: [] }));

    const page = fixture.componentInstance;
    page.loadBorrowers();
    const sent = http.expectOne((request) => request.url.startsWith('/api/Library/borrowers'));
    expect(query(sent.request.urlWithParams).get('borrowerType')).toBe('Student');
    sent.flush(json([{ id: 'person-1', name: 'Zain Ali' }]));
    await vi.waitFor(() => expect(page.borrowers()?.map((b) => b.name)).toEqual(['Zain Ali']));
  });

  it('loads the borrowers when the empty list is clicked, and says so when there is nobody', async () => {
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'North' }]));
    http.expectOne(RULES_URL).flush(json(DEFAULT_RULES));
    await vi.waitFor(() => expect(fixture.componentInstance.campusId()).toBe('campus-1'));
    http.expectOne(CATALOG_URL).flush(json({ books: [], openLoans: [] }));
    fixture.detectChanges();

    const select = (fixture.nativeElement as HTMLElement).querySelector<HTMLElement>('mat-select[formcontrolname="borrowerId"]')!;
    select.click();
    fixture.detectChanges();

    // The select reports that it opened a moment after the click.
    const sent = await vi.waitFor(() => http.expectOne((request) => request.url.startsWith('/api/Library/borrowers')));
    fixture.detectChanges();
    expect(select.getAttribute('aria-expanded')).toBe('true');
    expect(document.body.textContent).toContain('Loading...');

    sent.flush(json([]));
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(document.body.textContent).toContain('No borrowers on this campus');
    });
  });

  it('removes a title only after the confirmation', async () => {
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'North' }]));
    http.expectOne(RULES_URL).flush(json(DEFAULT_RULES));
    await vi.waitFor(() => expect(fixture.componentInstance.campusId()).toBe('campus-1'));
    http.expectOne(CATALOG_URL).flush(json({ books: [], openLoans: [] }));

    fixture.componentInstance.removeBook({ id: 'book-1', title: 'Dune' });
    http.expectNone((request) => request.method === 'DELETE');
    const confirm = await vi.waitFor(() => {
      const button = [...document.querySelectorAll('mat-dialog-container button')].find((b) => b.textContent?.trim() === 'Remove');
      expect(button).toBeTruthy();
      return button as HTMLButtonElement;
    });
    confirm.click();

    const sent = await vi.waitFor(() => http.expectOne((request) => request.method === 'DELETE' && request.url === '/api/Library/books/book-1'));
    sent.flush(null, { status: 204, statusText: 'No Content' });
    await vi.waitFor(() => http.expectOne(CATALOG_URL).flush(json({ books: [], openLoans: [] })));
  });
});
