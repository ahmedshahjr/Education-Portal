import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { LocalDatePipe } from '../../core/i18n/local-date.pipe';
import { problemMessages } from '../../core/http/problem-details';
import { gradeText, overallResult, percentageText, subjectMarks, subjectResult } from '../../shared/exams/exam-result-labels';
import { saveDownload } from '../../shared/files/save-file';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { MyTermResultDto, StudentPortalClient } from '../../web-api-client';

/** One exam term in the term filter: its public id and the label shown to the student. */
interface TermOption {
  readonly id: string;
  readonly label: string;
}

/**
 * The signed-in student's own published results (EDP-64). The server returns only the student's approved marks in published
 * terms; a draft or an unpublished term is never listed. The subject and exam term filters are applied by the server. For
 * anyone who is not a student the list is empty.
 */
@Component({
  selector: 'app-student-results-page',
  imports: [MatTableModule, MatCardModule, MatFormFieldModule, MatSelectModule, PageHeaderComponent, LoadingStateComponent, EmptyStateComponent, LocalDatePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './student-results.page.html',
  styleUrl: './student-results.page.css',
})
export class StudentResultsPage {
  private readonly studentPortal = inject(StudentPortalClient);

  protected readonly terms = signal<readonly MyTermResultDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly pdfError = signal<string | null>(null);

  protected readonly subjectMarks = subjectMarks;
  protected readonly subjectResult = subjectResult;
  protected readonly overallResult = overallResult;
  protected readonly percentageText = percentageText;
  protected readonly gradeText = gradeText;

  /** The chosen filters. An empty value means no filter. */
  protected readonly subjectFilter = signal('');
  protected readonly termFilter = signal('');
  protected readonly filtered = computed(() => this.subjectFilter() !== '' || this.termFilter() !== '');

  /** The filter choices come from the unfiltered list, so choosing one filter never hides the options of the other. */
  protected readonly subjectOptions = signal<readonly string[]>([]);
  protected readonly termOptions = signal<readonly TermOption[]>([]);

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loadError.set(null);
    const subject = this.subjectFilter() || undefined;
    const examTermId = this.termFilter() || undefined;
    this.studentPortal.getMyPublishedResults(subject, examTermId).subscribe({
      next: (terms) => {
        this.terms.set(terms);
        if (!this.filtered()) {
          this.subjectOptions.set(distinctSubjects(terms));
          this.termOptions.set(terms.map((term) => ({ id: term.examTermId, label: `${term.examTermName} · ${term.academicYear}` })));
        }
      },
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  protected onSubjectChange(subject: string | null): void {
    this.subjectFilter.set(subject ?? '');
    this.load();
  }

  protected onTermChange(examTermId: string | null): void {
    this.termFilter.set(examTermId ?? '');
    this.load();
  }

  /** Downloads one published term as a report card PDF (EDP-64). */
  protected downloadResult(term: MyTermResultDto): void {
    this.pdfError.set(null);
    saveDownload(
      document,
      this.studentPortal.getMyPublishedResultPdf(term.examTermId),
      `report-card-${term.examTermName}.pdf`,
      (error: unknown) => this.pdfError.set(problemMessages(error)[0]),
    );
  }
}

function distinctSubjects(terms: readonly MyTermResultDto[]): string[] {
  return [...new Set(terms.flatMap((term) => term.subjects.map((subject) => subject.subject)))].sort((a, b) => a.localeCompare(b));
}
