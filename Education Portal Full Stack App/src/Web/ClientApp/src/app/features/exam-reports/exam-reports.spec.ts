import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { describe, expect, it, vi } from 'vitest';
import { RightsService } from '../../core/rights/rights.service';
import { API_BASE_URL } from '../../web-api-client';
import { ExamReportsPage } from './exam-reports.page';

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const TERM = '0190f3a0-0000-7000-8000-000000000201';
const STUDENT = '0190f3a0-0000-7000-8000-000000000202';
const OTHER_TERM = '0190f3a0-0000-7000-8000-000000000203';

const RESULTS = [
  {
    studentId: STUDENT,
    studentName: 'Ali Raza',
    subjects: [
      { subject: 'Mathematics', obtained: 45, maximum: 50, passed: true },
      { subject: 'Physics', obtained: 20, maximum: 50, passed: false },
    ],
    total: 65,
    maximum: 100,
    percentage: 65,
  },
];

const PASSING_STUDENT = {
  studentId: '0190f3a0-0000-7000-8000-000000000204',
  studentName: 'Sana Iqbal',
  subjects: [
    { subject: 'Mathematics', obtained: 48, maximum: 50, passed: true, isPending: false, isAbsent: false, isExempt: false },
    { subject: 'Physics', obtained: 40, maximum: 50, passed: true, isPending: false, isAbsent: false, isExempt: false },
  ],
  total: 88,
  maximum: 100,
  percentage: 88,
};

function configure() {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([]), { provide: API_BASE_URL, useValue: '' }],
  });
}

describe('ExamReportsPage', () => {
  async function render() {
    configure();
    const fixture = TestBed.createComponent(ExamReportsPage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/ExamTerms').flush(
      blob([{ id: TERM, name: 'Mid-term', academicYear: '2026-2027', campusId: STUDENT, paperCount: 2, approvedCount: 2 }])
    );
    const page = fixture.componentInstance as unknown as { form: { patchValue(v: object): void } };
    page.form.patchValue({ termId: TERM });
    fixture.detectChanges();
    return { fixture, http, element: fixture.nativeElement as HTMLElement, page: fixture.componentInstance as unknown as { show(): void } };
  }

  it('requests the results of the chosen term', async () => {
    const { fixture, http, page } = await render();
    page.show();
    fixture.detectChanges();

    http.expectOne(`/api/ExamTerms/${TERM}/results`).flush(blob(RESULTS));
  });

  it('prints one report card per student, with the subjects not passed', async () => {
    const { fixture, http, element, page } = await render();
    page.show();
    fixture.detectChanges();
    http.expectOne(`/api/ExamTerms/${TERM}/results`).flush(blob(RESULTS));

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Ali Raza');
    });
    expect(element.querySelectorAll('section.report-card')).toHaveLength(1);
    expect(element.textContent).toContain('Physics');
    expect(element.textContent).toContain('20/50');
    expect(element.textContent).toContain('65/100');
  });

  it('prints the class as a broadsheet table with a column for each subject', async () => {
    const { fixture, http, element, page } = await render();
    (fixture.componentInstance as unknown as { form: { patchValue(v: object): void } }).form.patchValue({ layout: 'broadsheet' });
    page.show();
    fixture.detectChanges();
    http.expectOne(`/api/ExamTerms/${TERM}/results`).flush(blob(RESULTS));

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.querySelector('section.broadsheet')).not.toBeNull();
    });
    const headers = [...element.querySelectorAll('section.broadsheet thead th')].map((th) => th.textContent?.trim());
    expect(headers).toEqual(['Student', 'Mathematics', 'Physics', 'Total']);
  });

  it('shows the server answer and no report when the term is not published', async () => {
    const { fixture, http, element, page } = await render();
    page.show();
    fixture.detectChanges();
    http.expectOne(`/api/ExamTerms/${TERM}/results`).flush(
      blob({ title: 'The term is not published yet.', status: 400 }),
      { status: 400, statusText: 'Bad Request' }
    );

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.querySelector('[role="alert"]')).not.toBeNull();
    });
    expect(element.querySelector('section.print-sheet')).toBeNull();
  });

  it('narrows the report cards to the students who passed, or who did not pass', async () => {
    const { fixture, http, element, page } = await render();
    page.show();
    fixture.detectChanges();
    http.expectOne(`/api/ExamTerms/${TERM}/results`).flush(blob([...RESULTS, PASSING_STUDENT]));
    const control = fixture.componentInstance as unknown as { onResultFilterChange(filter: string): void };

    control.onResultFilterChange('failed');
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.querySelectorAll('section.report-card')).toHaveLength(1);
    });
    expect(element.textContent).toContain('Ali Raza');
    expect(element.textContent).not.toContain('Sana Iqbal');

    control.onResultFilterChange('passed');
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Sana Iqbal');
    });
    expect(element.textContent).not.toContain('Ali Raza');
  });

  it('shows the pass or fail result of each student on the report card', async () => {
    const { fixture, http, element, page } = await render();
    page.show();
    fixture.detectChanges();
    http.expectOne(`/api/ExamTerms/${TERM}/results`).flush(blob([...RESULTS, PASSING_STUDENT]));

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Sana Iqbal');
    });
    const results = [...element.querySelectorAll('section.report-card tfoot tr')].map((tr) => tr.textContent ?? '');
    expect(results.some((text) => text.includes('Pass or fail') && text.includes('Not passed'))).toBe(true);
    expect(results.some((text) => text.includes('Pass or fail') && text.includes('Passed'))).toBe(true);
  });

  it('offers only the terms of the chosen academic year', async () => {
    configure();
    const fixture = TestBed.createComponent(ExamReportsPage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/ExamTerms').flush(
      blob([
        { id: TERM, name: 'Mid-term', academicYear: '2026-2027', campusId: STUDENT, campusName: 'Main', paperCount: 2, approvedCount: 2 },
        { id: OTHER_TERM, name: 'Final', academicYear: '2027-2028', campusId: STUDENT, campusName: 'Main', paperCount: 1, approvedCount: 1 },
      ])
    );
    const control = fixture.componentInstance as unknown as {
      onYearChange(year: string): void;
      visibleTerms(): readonly { name: string }[];
      academicYears(): readonly string[];
    };
    await vi.waitFor(() => expect(control.academicYears()).toEqual(['2026-2027', '2027-2028']));
    expect(control.visibleTerms()).toHaveLength(2);

    control.onYearChange('2027-2028');
    expect(control.visibleTerms().map((term) => term.name)).toEqual(['Final']);
  });

  it('downloads one student\'s report card as a PDF from the server', async () => {
    const { fixture, http, element, page } = await render();
    page.show();
    fixture.detectChanges();
    http.expectOne(`/api/ExamTerms/${TERM}/results`).flush(blob(RESULTS));
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Ali Raza');
    });

    const download = [...element.querySelectorAll<HTMLButtonElement>('button')].find((b) => b.textContent?.includes('Download PDF'))!;
    download.click();

    http
      .expectOne(`/api/ExamTerms/${TERM}/results/${STUDENT}/pdf`)
      .flush(new Blob(['%PDF-1.4'], { type: 'application/pdf' }), { headers: { 'Content-Type': 'application/pdf' } });
  });

  it('hides the batch downloads from a user without the Export right', async () => {
    const { fixture, http, element, page } = await render();
    page.show();
    fixture.detectChanges();
    http.expectOne(`/api/ExamTerms/${TERM}/results`).flush(blob(RESULTS));
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Ali Raza');
    });

    expect(element.textContent).not.toContain('Export broadsheet (CSV)');
    expect(element.textContent).not.toContain('Download report cards (ZIP)');
  });

  it('downloads the broadsheet CSV and the report card ZIP for a user with the Export right', async () => {
    TestBed.resetTestingModule();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        { provide: API_BASE_URL, useValue: '' },
        { provide: RightsService, useValue: { can: () => true } },
      ],
    });
    const fixture = TestBed.createComponent(ExamReportsPage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/ExamTerms').flush(
      blob([{ id: TERM, name: 'Mid-term', academicYear: '2026-2027', campusId: STUDENT, campusName: 'Main', paperCount: 2, approvedCount: 2 }])
    );
    const page = fixture.componentInstance as unknown as { form: { patchValue(v: object): void }; show(): void };
    page.form.patchValue({ termId: TERM });
    page.show();
    fixture.detectChanges();
    http.expectOne(`/api/ExamTerms/${TERM}/results`).flush(blob(RESULTS));
    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Export broadsheet (CSV)');
    });

    const csv = [...element.querySelectorAll<HTMLButtonElement>('button')].find((b) => b.textContent?.includes('Export broadsheet'))!;
    csv.click();
    http
      .expectOne(`/api/ExamTerms/${TERM}/broadsheet`)
      .flush(new Blob(['Student\r\n'], { type: 'text/csv' }), { headers: { 'Content-Type': 'text/csv' } });

    const zip = [...element.querySelectorAll<HTMLButtonElement>('button')].find((b) => b.textContent?.includes('Download report cards'))!;
    zip.click();
    http
      .expectOne(`/api/ExamTerms/${TERM}/report-cards`)
      .flush(new Blob(['PK'], { type: 'application/zip' }), { headers: { 'Content-Type': 'application/zip' } });
  });
});
