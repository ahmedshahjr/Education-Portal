import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL } from '../../web-api-client';
import { StudentImportPage } from './student-import.page';
import { ADMISSION_NUMBER_WORKBOOK, ARREARS_WORKBOOK, BAD_WORKBOOK, GOOD_WORKBOOK, workbookFile } from './student-import.fixtures';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const setup = () => {
  TestBed.configureTestingModule({
    imports: [StudentImportPage],
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
  });
  const fixture = TestBed.createComponent(StudentImportPage);
  return { fixture, http: TestBed.inject(HttpTestingController) };
};

/** Opens the page, picks the good workbook for campus c1, and answers the browser check's lookups. */
const checkGoodFile = async (fixture: ComponentFixture<StudentImportPage>, http: HttpTestingController) => {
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
  return page;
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

  it('shows opening arrears that are not an amount of money', async () => {
    const { fixture, http } = setup();
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([{ id: 'c1', name: 'Main campus' }]));
    const page = fixture.componentInstance;
    page.campusId.set('c1');
    page.chooseFile({ target: { files: [workbookFile(ARREARS_WORKBOOK)] } } as unknown as Event);

    page.check();
    await vi.waitFor(() => {
      http.expectOne('/api/ClassOfferings').flush(json([{ id: 'o1', campusId: 'c1', level: 'Class1' }]));
      http.expectOne('/api/CountryPacks/current').flush(json({ identityDocuments: ['Cnic'] }));
    });

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(fixture.nativeElement.textContent).toContain('Enter the amount as a number, for example 1500 or 1500.50.');
    });
    http.expectNone('/api/StudentImports/preview');
  });

  it('refuses an admission number of another campus or one the file repeats', async () => {
    const { fixture, http } = setup();
    fixture.detectChanges();
    http.expectOne('/api/Campuses').flush(json([{ id: 'c1', name: 'Main campus', code: '0001' }]));
    const page = fixture.componentInstance;
    page.campusId.set('c1');
    page.chooseFile({ target: { files: [workbookFile(ADMISSION_NUMBER_WORKBOOK)] } } as unknown as Event);

    page.check();
    await vi.waitFor(() => {
      http.expectOne('/api/ClassOfferings').flush(json([{ id: 'o1', campusId: 'c1', level: 'Class1' }]));
      http.expectOne('/api/CountryPacks/current').flush(json({ identityDocuments: [] }));
    });

    await vi.waitFor(() => expect(page.preview()?.errors.map((e) => e.rowNumber)).toEqual([2, 4]));
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Use the format ADM-CCCC-YYYY-NNNN with the code of this campus.');
    expect(fixture.nativeElement.textContent).toContain('This admission number is in the file more than once.');
    http.expectNone('/api/StudentImports/preview');
  });

  it('sends a file that passes the browser check to the server, which checks it again', async () => {
    const { fixture, http } = setup();
    const page = await checkGoodFile(fixture, http);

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
    const page = await checkGoodFile(fixture, http);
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

  it('offers the row problems of the check as a CSV file', async () => {
    const createObjectUrl = vi.fn(() => 'blob:errors');
    vi.stubGlobal('URL', Object.assign(URL, { createObjectURL: createObjectUrl, revokeObjectURL: vi.fn() }));
    const { fixture, http } = setup();
    await checkGoodFile(fixture, http);
    await vi.waitFor(() =>
      http.expectOne('/api/StudentImports/preview').flush({ totalRows: 1, validRows: 0, errors: [{ rowNumber: 2, column: 'Class', message: '=Bad' }] }),
    );
    fixture.detectChanges();

    const button = [...fixture.nativeElement.querySelectorAll('button')].find((b) => (b as HTMLElement).textContent?.includes('Download the error report'));
    (button as HTMLButtonElement).click();

    const blob = createObjectUrl.mock.calls[0] as unknown as [Blob];
    expect(await blob[0].text()).toContain('"2","Class","\'=Bad"');
    vi.unstubAllGlobals();
  });

  it('shows why the server refused the file', async () => {
    const { fixture, http } = setup();
    await checkGoodFile(fixture, http);
    await vi.waitFor(() =>
      http
        .expectOne('/api/StudentImports/preview')
        .flush({ errors: { File: ['The file has no student rows.'] } }, { status: 400, statusText: 'Bad Request' }),
    );
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('The file has no student rows.');
  });
});
