import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL, MarkSheetStatus } from '../../web-api-client';
import { MarkSheetFilter } from './mark-sheets.logic';
import { MarkSheetsPage } from './mark-sheets.page';

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });
const TERM = '0190f3a0-0000-7000-8000-000000000301';
const PAPER = '0190f3a0-0000-7000-8000-000000000302';

const sheet = (change: object) => ({
  paperId: PAPER,
  examTermId: TERM,
  termName: 'Mid-term',
  academicYear: '2026-2027',
  campusId: '0190f3a0-0000-7000-8000-000000000303',
  campusName: 'Main campus',
  classLevel: 'Class1',
  sectionNames: ['A', 'B'],
  courseName: 'Mathematics',
  teacherName: 'Sara Khan',
  submittedByName: null,
  submittedAt: null,
  status: 'Draft',
  ...change,
});

describe('MarkSheetsPage', () => {
  async function render(rows: unknown[]) {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([]), { provide: API_BASE_URL, useValue: '' }],
    });
    const fixture = TestBed.createComponent(MarkSheetsPage);
    fixture.detectChanges();
    TestBed.inject(HttpTestingController).expectOne('/api/MarkSheets').flush(blob(rows));
    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Mathematics');
    });
    const page = fixture.componentInstance as unknown as { narrow(change: Partial<MarkSheetFilter>): void; filter(): MarkSheetFilter };
    return { fixture, element, page };
  }

  const bodyText = (element: HTMLElement) => element.querySelector('tbody')?.textContent ?? '';

  it('shows each sheet with its class, sections, teacher, status and a link to open it', async () => {
    const { element } = await render([sheet({})]);

    expect(bodyText(element)).toContain('Mid-term (2026-2027)');
    expect(bodyText(element)).toContain('Class 1 - A, B');
    expect(bodyText(element)).toContain('Sara Khan');
    expect(element.querySelector('app-status-badge')?.textContent).toContain('Draft');
    const link = element.querySelector(`a[href="/exam-terms/${TERM}/mark-sheets/${PAPER}"]`);
    expect(link?.getAttribute('aria-label')).toBe('Open the mark sheet of Mathematics');
  });

  it('names an administrator who sent a sheet, and nobody while it was not sent', async () => {
    const { element } = await render([
      sheet({}),
      sheet({ paperId: '0190f3a0-0000-7000-8000-000000000304', courseName: 'Physics', submittedAt: '2026-12-10T08:00:00Z', status: 'Submitted' }),
    ]);
    const rows = [...element.querySelectorAll('tbody tr')].map((row) => row.textContent ?? '');

    expect(rows.find((row) => row.includes('Physics'))).toContain('Administrator');
    expect(rows.find((row) => row.includes('Mathematics'))).not.toContain('Administrator');
  });

  it('narrows the list by status, and clears the term when the campus changes', async () => {
    const { fixture, element, page } = await render([
      sheet({}),
      sheet({ paperId: '0190f3a0-0000-7000-8000-000000000304', courseName: 'Physics', status: 'Approved' }),
    ]);

    page.narrow({ examTermId: TERM });
    page.narrow({ status: MarkSheetStatus.Approved });
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(bodyText(element)).not.toContain('Mathematics');
    });
    expect(bodyText(element)).toContain('Physics');

    page.narrow({ campusId: '' });
    expect(page.filter().examTermId).toBe('');
  });
});
