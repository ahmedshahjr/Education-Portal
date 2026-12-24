import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL } from '../../web-api-client';
import { StudentImportPage } from './student-import.page';
import { BAD_WORKBOOK, GOOD_WORKBOOK, workbookFile } from './student-import.fixtures';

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

  it('shows a wrong row from the browser check and does not send the file', async () => {
    const { fixture, http } = setup();
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([{ id: 'c1', name: 'Main campus' }]));
    const page = fixture.componentInstance;
    page.campusId.set('c1');
    page.chooseFile({ target: { files: [workbookFile(BAD_WORKBOOK)] } } as unknown as Event);

    page.check();
    await vi.waitFor(() => {
      http.expectOne('/api/ClassOfferings').flush(json([{ id: 'o1', campusId: 'c1', level: 'Class1' }]));
      http.expectOne('/api/CountryPacks/current').flush(json({ identityDocuments: ['Cnic'] }));
    });

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(fixture.nativeElement.textContent).toContain('Use the date format yyyy-MM-dd.');
      expect(fixture.nativeElement.textContent).toContain('This class is not offered on the campus.');
      const importButton = [...fixture.nativeElement.querySelectorAll('button')].find((b) => (b as HTMLButtonElement).textContent?.includes('Import all students')) as HTMLButtonElement;
      expect(importButton.disabled).toBe(true);
    });
    http.expectNone('/api/StudentImports/preview');
  });

  it('sends a file that passes the browser check to the server, which checks it again', async () => {
    const { fixture, http } = setup();
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([{ id: 'c1', name: 'Main campus' }]));
    const page = fixture.componentInstance;
    page.campusId.set('c1');
    page.chooseFile({ target: { files: [workbookFile(GOOD_WORKBOOK)] } } as unknown as Event);

    page.check();
    await vi.waitFor(() => {
      http.expectOne('/api/ClassOfferings').flush(json([{ id: 'o1', campusId: 'c1', level: 'Class1' }]));
      http.expectOne('/api/CountryPacks/current').flush(json({ identityDocuments: [] }));
    });

    await vi.waitFor(() => {
      const request = http.expectOne('/api/StudentImports/preview');
      expect(request.request.method).toBe('POST');
      request.flush({ totalRows: 1, validRows: 1, errors: [] });
    });
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(fixture.nativeElement.textContent).toContain('1 of 1 rows are valid.');
    });
  });

  it('shows the commit summary with the students imported, households linked and enrolments created', async () => {
    const { fixture, http } = setup();
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([{ id: 'c1', name: 'Main campus' }]));
    const page = fixture.componentInstance;
    page.campusId.set('c1');
    page.chooseFile({ target: { files: [workbookFile(GOOD_WORKBOOK)] } } as unknown as Event);

    page.check();
    await vi.waitFor(() => {
      http.expectOne('/api/ClassOfferings').flush(json([{ id: 'o1', campusId: 'c1', level: 'Class1' }]));
      http.expectOne('/api/CountryPacks/current').flush(json({ identityDocuments: [] }));
    });
    await vi.waitFor(() => {
      http.expectOne('/api/StudentImports/preview').flush({ totalRows: 1, validRows: 1, errors: [] });
    });

    await vi.waitFor(() => {
      fixture.detectChanges();
      const button = [...fixture.nativeElement.querySelectorAll('button')].find((b) => b.textContent?.includes('Import all')) as HTMLButtonElement;
      expect(button.disabled).toBe(false);
      button.click();
    });
    http.expectOne((request) => request.url === '/api/StudentImports' && request.method === 'POST').flush({
      batchId: 'b1',
      importedCount: 1,
      householdsLinked: 1,
      enrolmentsCreated: 1,
    });

    await vi.waitFor(() => {
      fixture.detectChanges();
      const text = fixture.nativeElement.textContent;
      expect(text).toContain('Imported 1 students.');
      expect(text).toContain("1 linked to a sibling's household, 1 enrolments created.");
    });
  });
});
