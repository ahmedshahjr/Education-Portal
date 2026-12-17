import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL } from '../../web-api-client';
import { StudentImportHistoryPage } from './student-import-history.page';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const setup = () => {
  TestBed.configureTestingModule({
    imports: [StudentImportHistoryPage],
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
  });
  const fixture = TestBed.createComponent(StudentImportHistoryPage);
  return { fixture, http: TestBed.inject(HttpTestingController) };
};

describe('StudentImportHistoryPage', () => {
  it('lists each import with its counts and an error report only for a refused one', async () => {
    const { fixture, http } = setup();
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([{ id: 'c1', name: 'Main campus' }]));
    http.expectOne((request) => request.url === '/api/StudentImports/batches').flush([
      { batchId: 'b1', campusId: 'c1', importedAt: '2026-12-17T07:00:00Z', totalRows: 2, importedCount: 2, errorCount: 0, outcome: 'Imported' },
      { batchId: 'b2', campusId: 'c1', importedAt: '2026-12-17T08:00:00Z', totalRows: 3, importedCount: 0, errorCount: 1, outcome: 'Refused' },
    ]);

    await vi.waitFor(() => {
      fixture.detectChanges();
      const text = fixture.nativeElement.textContent;
      expect(text).toContain('Main campus');
      expect(text).toContain('Refused, nothing saved');
    });

    const links = fixture.nativeElement.querySelectorAll('a[download]');
    expect(links.length).toBe(1);
    expect(links[0].getAttribute('href')).toBe('/api/StudentImports/batches/b2/errors');
  });

  it('asks only for the chosen campus when the filter changes', () => {
    const { fixture, http } = setup();
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([]));
    http.expectOne((request) => request.url === '/api/StudentImports/batches').flush([]);

    fixture.componentInstance.filterBy('c1');

    http.expectOne((request) => request.url === '/api/StudentImports/batches' && request.params.get('campusId') === 'c1').flush([]);
  });

  it('shows the empty message when no file has been imported', async () => {
    const { fixture, http } = setup();
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([]));
    http.expectOne((request) => request.url === '/api/StudentImports/batches').flush([]);

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(fixture.nativeElement.textContent).toContain('No student files have been imported yet.');
    });
  });
});
