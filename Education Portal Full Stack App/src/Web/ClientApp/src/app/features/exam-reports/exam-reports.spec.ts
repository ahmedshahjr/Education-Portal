import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL } from '../../web-api-client';
import { ExamReportsPage } from './exam-reports.page';

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const TERM = '0190f3a0-0000-7000-8000-000000000201';
const STUDENT = '0190f3a0-0000-7000-8000-000000000202';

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
});
