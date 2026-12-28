import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL } from '../../web-api-client';
import { MyBorrowedBooksPage } from './my-borrowed-books.page';

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

async function render(loans: unknown[]) {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
  });
  const fixture = TestBed.createComponent(MyBorrowedBooksPage);
  fixture.detectChanges();
  TestBed.inject(HttpTestingController).expectOne('/api/Library/my-loans').flush(blob(loans));
  const element = fixture.nativeElement as HTMLElement;
  await vi.waitFor(() => {
    fixture.detectChanges();
    expect(element.querySelector('app-loading-state')).toBeNull();
  });
  return element;
}

describe('MyBorrowedBooksPage (integration)', () => {
  it('lists the books with their dates and a fine', async () => {
    const element = await render([{ title: 'Dune', author: 'Herbert', borrowedOn: '2026-12-01', dueDate: '2026-12-15', returnedOn: '2026-12-18', fine: 3 }]);

    expect(element.textContent).toContain('Dune');
    expect(element.textContent).toContain('Returned');
    expect(element.textContent).toContain('Fine 3');
  });

  it('says so when nothing was borrowed', async () => {
    const element = await render([]);

    expect(element.textContent).toContain('No borrowed books');
  });
});
