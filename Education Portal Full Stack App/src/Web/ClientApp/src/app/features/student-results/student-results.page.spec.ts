import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { MatSelect } from '@angular/material/select';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL } from '../../web-api-client';
import { StudentResultsPage } from './student-results.page';

const midTerm = {
  examTermId: '0190f3a0-0000-7000-8000-000000000001',
  examTermName: 'Mid Term',
  academicYear: '2026-27',
  publishedAt: '2026-12-20T09:00:00Z',
  subjects: [{ subject: 'Math', obtained: 80, maximum: 100, passed: true }],
  total: 80,
  maximum: 100,
  percentage: 80,
};

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

function configure() {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
  });
}

/** The page's two filter dropdowns: the subject one first, then the exam term one. */
function filterSelects(fixture: ComponentFixture<StudentResultsPage>) {
  return fixture.debugElement.queryAll(By.directive(MatSelect)).map((debug) => debug.componentInstance as MatSelect);
}

describe('StudentResultsPage', () => {
  it('shows the student\'s published term with each subject and the total', async () => {
    configure();
    const fixture = TestBed.createComponent(StudentResultsPage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/StudentPortal/me/results').flush(
      blob([
        midTerm,
      ])
    );

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(element.textContent).toContain('Mid Term');
    });
    expect(element.textContent).toContain('Math');
    expect(element.textContent).toContain('80 / 100');
    expect(element.textContent).toContain('80%');
  });

  it('shows when each term was published', async () => {
    configure();
    const fixture = TestBed.createComponent(StudentResultsPage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/StudentPortal/me/results').flush(blob([midTerm]));

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(element.textContent).toContain('Published');
    });
  });

  it('asks the server for the results of the chosen subject', async () => {
    configure();
    const fixture = TestBed.createComponent(StudentResultsPage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/StudentPortal/me/results').flush(blob([midTerm]));

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(element.textContent).toContain('Mid Term');
    });

    filterSelects(fixture)[0].valueChange.emit('Math');
    http
      .expectOne((request) => request.urlWithParams === '/api/StudentPortal/me/results?subject=Math')
      .flush(blob([midTerm]));
    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(element.textContent).toContain('Subject total');
    });
  });

  it('asks the server for the results of the chosen exam term', async () => {
    configure();
    const fixture = TestBed.createComponent(StudentResultsPage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/StudentPortal/me/results').flush(blob([midTerm]));

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(element.textContent).toContain('Mid Term');
    });

    filterSelects(fixture)[1].valueChange.emit(midTerm.examTermId);
    http
      .expectOne(
        (request) => request.urlWithParams === `/api/StudentPortal/me/results?examTermId=${midTerm.examTermId}`,
      )
      .flush(blob([midTerm]));
  });

  it('shows the no-match state when the filters hide every result', async () => {
    configure();
    const fixture = TestBed.createComponent(StudentResultsPage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/StudentPortal/me/results').flush(blob([midTerm]));

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(element.textContent).toContain('Mid Term');
    });

    filterSelects(fixture)[0].valueChange.emit('Biology');
    http
      .expectOne((request) => request.urlWithParams === '/api/StudentPortal/me/results?subject=Biology')
      .flush(blob([]));

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(element.textContent).toContain('No results match these filters');
    });
  });

  it('downloads one published term as a report card PDF', async () => {
    configure();
    const fixture = TestBed.createComponent(StudentResultsPage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/StudentPortal/me/results').flush(
      blob([
        midTerm,
      ])
    );
    const click = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => undefined);
    vi.spyOn(URL, 'createObjectURL').mockReturnValue('blob:report');
    vi.spyOn(URL, 'revokeObjectURL').mockImplementation(() => undefined);

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(element.textContent).toContain('Mid Term');
    });

    [...element.querySelectorAll<HTMLButtonElement>('button')].find((b) => b.textContent?.includes('Download report card PDF'))?.click();
    http
      .expectOne('/api/StudentPortal/me/results/0190f3a0-0000-7000-8000-000000000001/pdf')
      .flush(new Blob(['%PDF-1.4'], { type: 'application/pdf' }));

    await vi.waitFor(() => {
      expect(click).toHaveBeenCalled();
    });
    click.mockRestore();
  });

  it('shows the empty state when no term is published', async () => {
    configure();
    const fixture = TestBed.createComponent(StudentResultsPage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/StudentPortal/me/results').flush(blob([]));

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(element.textContent).toContain('No published results yet');
    });
  });

  it('shows the error state when the results cannot be loaded', async () => {
    configure();
    const fixture = TestBed.createComponent(StudentResultsPage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/StudentPortal/me/results').flush(blob({ title: 'Forbidden' }), { status: 403, statusText: 'Forbidden' });

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(element.textContent).toContain('Your results could not be loaded');
    });
  });
});
