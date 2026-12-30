import { provideHttpClient } from '@angular/common/http';
import { Type } from '@angular/core';
import { By } from '@angular/platform-browser';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { openedDialog, provideRights } from '../../shared/testing/form-test-helpers';
import { buttonWithText, until } from '../../shared/testing/http-test-helpers';
import { AccessRight, LibraryCopyStatus } from '../../web-api-client';
import { SEARCH_MAX_LENGTH } from './library.logic';
import { LibraryPage } from './library.page';
import { LibraryTitleDetailComponent } from './library-title-detail.component';

/** The query parameters of a request, read from its full URL (the client writes them into the URL). */
const query = (url: string) => new URL(url, 'http://localhost').searchParams;

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });
const CATALOG_URL = '/api/Library/catalog?campusId=campus-1';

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
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([]), provideRights(...Object.values(AccessRight))],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(LibraryPage);
  });

  afterEach(() => {
    http.verify();
    document.querySelectorAll('.cdk-overlay-container').forEach((overlay) => overlay.replaceChildren());
  });

  async function chooseCampus(): Promise<void> {
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'North' }]));
    await vi.waitFor(() => expect(fixture.componentInstance.campusId()).toBe('campus-1'));
  }

  /** The part of the page that holds a form or the title detail. */
  function child<T>(component: Type<T>): T {
    fixture.detectChanges();
    return fixture.debugElement.query(By.directive(component)).componentInstance as T;
  }

  it('shows the catalogue and the open loans with the fine so far', async () => {
    fixture.detectChanges();
    await chooseCampus();
    http.expectOne(CATALOG_URL).flush(json(catalog));

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Dune');
      expect(element.textContent).toContain('DUNE-1');
      expect(element.textContent).toContain('Zain Ali');
    });
  });

  /** Opens the page on the campus with an empty catalogue, then returns the component. */
  const openCatalogue = async (body: unknown = { books: [], openLoans: [] }) => {
    fixture.detectChanges();
    await chooseCampus();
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
    fixture.detectChanges();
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

    // Only the copy on the shelf can be written off here; the one on loan is closed from its loan.
    const writeOff = [...element.querySelectorAll<HTMLButtonElement>('.library__detail button')].filter((button) => button.textContent?.trim() === 'Write off');
    expect(writeOff).toHaveLength(1);
    writeOff[0].click();
    expect((await openedDialog('app-write-off-copy-dialog')).textContent).toContain('DUNE-2');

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
    fixture.detectChanges();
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
    fixture.detectChanges();
    http.expectOne('/api/Library/books/book-1').flush(json({ message: 'Not found' }), { status: 404, statusText: 'Not Found' });
    await new Promise((resolve) => setTimeout(resolve, 100));

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('The title could not be loaded');
    });
  });

  it('removes a title only after the confirmation', async () => {
    fixture.detectChanges();
    await chooseCampus();
    http.expectOne(CATALOG_URL).flush(json({ books: [], openLoans: [] }));

    // The catalogue reply is read asynchronously; wait for it so it does not reload the title opened below.
    await vi.waitFor(() => expect(fixture.componentInstance.catalog()).not.toBeNull());
    fixture.componentInstance.openBook({ id: 'book-1' });
    const detail = child(LibraryTitleDetailComponent);
    fixture.detectChanges();
    http.expectOne('/api/Library/books/book-1').flush(json({ id: 'book-1', title: 'Dune', author: 'Herbert', category: 'Fiction', replacementCost: 30, copies: [], history: [], currencyDecimals: 2 }));
    detail.removeBook({ id: 'book-1', title: 'Dune' });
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

  /** Waits until the loan of the catalogue is drawn. */
  const openWithLoan = async () => {
    await openCatalogue(catalog);
    const element = fixture.nativeElement as HTMLElement;
    await until(fixture, () => expect(element.textContent).toContain('Zain Ali'));
    return element;
  };

  it.each([
    ['Lend a copy', 'app-lend-copy-dialog'],
    ['Take a copy back', 'app-loan-barcode-dialog'],
    ['Pay an overdue fine', 'app-loan-barcode-dialog'],
    ['Circulation rules', 'app-library-rules-dialog'],
    ['Return', 'app-loan-barcode-dialog'],
    ['Write off as lost', 'app-write-off-copy-dialog'],
  ])('opens a dialog from the button %s', async (button, selector) => {
    const element = await openWithLoan();

    buttonWithText(element, button)!.click();

    expect(await openedDialog(selector)).not.toBeNull();
    http.match((request) => request.method === 'GET');
  });

  it('takes the copy of a loan back and reads the catalogue again', async () => {
    const element = await openWithLoan();
    buttonWithText(element, 'Return')!.click();
    const dialog = await openedDialog('app-loan-barcode-dialog');
    expect(dialog.querySelector('input')!.value).toBe('DUNE-1');

    dialog.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();

    http.expectOne({ method: 'POST', url: '/api/Library/loans/return' }).flush(json(0));
    await vi.waitFor(() => http.expectOne(CATALOG_URL).flush(json({ books: [], openLoans: [] })));
  });

  it('adds a title on its own page, for the chosen campus', async () => {
    await openCatalogue();
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).querySelector('a[href="/library/books/new?campusId=campus-1"]')).not.toBeNull();
  });
});

describe('LibraryPage by right', () => {
  const buttons = ['Circulation rules', 'Pay an overdue fine', 'Take a copy back', 'Lend a copy', 'Add a title', 'Return', 'Write off as lost'];

  it.each([
    [AccessRight.Create, ['Add a title']],
    [AccessRight.Edit, ['Circulation rules', 'Pay an overdue fine', 'Take a copy back', 'Lend a copy', 'Return']],
    [AccessRight.Approve, ['Write off as lost']],
    [AccessRight.Delete, []],
  ])('shows only what the right %s allows', async (right, expected) => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([]), provideRights(AccessRight.View, right)] });
    const fixture = TestBed.createComponent(LibraryPage);
    const http = TestBed.inject(HttpTestingController);
    const element = fixture.nativeElement as HTMLElement;
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'North' }]));
    await vi.waitFor(() => http.expectOne(CATALOG_URL).flush(json(catalog)));
    await until(fixture, () => expect(element.textContent).toContain('Zain Ali'));

    const shown = [...element.querySelectorAll('button, a')].map((node) => node.textContent!.trim());

    expect(shown.filter((text) => buttons.includes(text))).toEqual(expected);
  });
});
