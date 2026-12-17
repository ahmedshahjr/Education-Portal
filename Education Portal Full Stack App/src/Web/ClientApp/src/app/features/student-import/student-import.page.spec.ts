import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL } from '../../web-api-client';
import { StudentImportPage } from './student-import.page';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const setup = () => {
  TestBed.configureTestingModule({
    imports: [StudentImportPage],
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
  });
  const fixture = TestBed.createComponent(StudentImportPage);
  return { fixture, http: TestBed.inject(HttpTestingController) };
};

describe('StudentImportPage', () => {
  it('lists the campuses and links to the template', () => {
    const { fixture, http } = setup();
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([{ id: 'c1', name: 'Main campus' }]));
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Download the template');
    expect(fixture.nativeElement.querySelector('a[download]').getAttribute('href')).toBe('/api/StudentImports/template');
  });

  it('refuses a file that is not a workbook before anything is sent', () => {
    const { fixture, http } = setup();
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([]));
    const page = fixture.componentInstance;

    page.chooseFile({ target: { files: [new File(['x'], 'roster.csv', { type: 'text/csv' })] } } as unknown as Event);
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Choose an Excel workbook (.xlsx).');
    expect(page.fileProblem()).toBe('type');
    http.expectNone('/api/StudentImports/preview');
  });

  it('shows every row error and keeps the import button off until the check passes', async () => {
    const { fixture, http } = setup();
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([{ id: 'c1', name: 'Main campus' }]));
    const page = fixture.componentInstance;
    page.campusId.set('c1');
    page.chooseFile({ target: { files: [new File(['x'], 'roster.xlsx')] } } as unknown as Event);
    page.check();

    const request = http.expectOne('/api/StudentImports/preview');
    expect(request.request.method).toBe('POST');
    request.flush({ totalRows: 2, validRows: 1, errors: [{ rowNumber: 3, column: 'Date of birth', message: 'Use the date format yyyy-MM-dd.' }] });

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(fixture.nativeElement.textContent).toContain('1 of 2 rows are valid.');
      expect(fixture.nativeElement.textContent).toContain('Date of birth');
    });
    const importButton = [...fixture.nativeElement.querySelectorAll('button')].find((b) => (b as HTMLButtonElement).textContent?.includes('Import all students')) as HTMLButtonElement;
    expect(importButton.disabled).toBe(true);
  });
});
