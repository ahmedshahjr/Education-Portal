import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { BrandingService } from '../../core/branding/branding.service';
import { problemMessages } from '../../core/http/problem-details';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { ExamResultRowDto, ExamTermDto, ExamTermsClient } from '../../web-api-client';

/** Which printed layout the page shows: one report card per student, or the class broadsheet with every subject in one table. */
export type PrintLayout = 'cards' | 'broadsheet';

/** One row of the broadsheet: the marks of each subject by its name, then the total. */
export interface BroadsheetRow {
  readonly studentName: string;
  readonly marks: ReadonlyMap<string, string>;
  readonly total: string;
}

/**
 * Printable exam results (EDP-37): the report cards of a published term, one per student, or the broadsheet with every
 * subject in one table. Pages are printed from the browser (Print, or Save as PDF), so no new package is needed. The results
 * come from the server, which shows them only once the term is published, so the page shows the server's answer when it is not.
 */
@Component({
  selector: 'app-exam-reports-page',
  imports: [ReactiveFormsModule, MatButtonModule, MatCardModule, MatFormFieldModule, MatSelectModule, PageHeaderComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './exam-reports.page.html',
  styleUrl: './exam-reports.css',
})
export class ExamReportsPage implements OnInit {
  private readonly termsClient = inject(ExamTermsClient);
  protected readonly branding = inject(BrandingService);

  protected readonly terms = signal<readonly ExamTermDto[]>([]);
  protected readonly results = signal<readonly ExamResultRowDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly busy = signal(false);

  protected readonly passedLabel = $localize`:@@examReports.passed:Passed`;
  protected readonly dashLabel = '—';
  protected readonly notPassedLabel = $localize`:@@examReports.notPassed:Not passed`;
  protected readonly pendingLabel = $localize`:@@examReports.pending:Pending`;
  protected readonly absentLabel = $localize`:@@examReports.absent:Absent`;
  protected readonly exemptLabel = $localize`:@@examReports.exempt:Exempt`;

  protected readonly form = inject(FormBuilder).nonNullable.group({
    campusId: [''],
    termId: ['', Validators.required],
    layout: ['cards' as PrintLayout, Validators.required],
  });

  /** The campuses of the terms the user may see, for the campus filter (EDP-10). */
  protected readonly campuses = signal<readonly { id: string; name: string }[]>([]);
  protected readonly allCampusesLabel = $localize`:@@examReports.allCampuses:All campuses`;
  protected readonly campusLabel = $localize`:@@examReports.colCampus:Campus`;

  protected readonly selectedTerm = computed(() => this.terms().find((t) => t.id === this.form.getRawValue().termId) ?? null);

  /** The subjects in the order they first appear, so the broadsheet columns follow the results. */
  protected readonly subjects = computed<readonly string[]>(() => {
    const names: string[] = [];
    for (const row of this.results() ?? []) {
      for (const subject of row.subjects) {
        if (!names.includes(subject.subject)) {
          names.push(subject.subject);
        }
      }
    }
    return names;
  });

  protected readonly broadsheet = computed<readonly BroadsheetRow[]>(() =>
    (this.results() ?? []).map((row) => ({
      studentName: row.studentName,
      marks: new Map(row.subjects.map((s) => [s.subject, `${s.obtained}/${s.maximum}`])),
      total: `${row.total}/${row.maximum} (${row.percentage}%)`,
    }))
  );

  ngOnInit(): void {
    this.termsClient.getExamTerms(undefined).subscribe({
      next: (terms) => {
        this.terms.set(terms);
        this.campuses.set(uniqueCampuses(terms));
      },
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  /** Narrows the terms to one campus; the server checks the user may see it. An empty choice lists every campus. */
  protected onCampusChange(): void {
    const campusId = this.form.getRawValue().campusId;
    this.form.patchValue({ termId: '' });
    this.results.set(null);
    this.termsClient.getExamTerms(campusId || undefined).subscribe({
      next: (terms) => this.terms.set(terms),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  /** Reads the results of the chosen term. A term that is not published gives the server's message. */
  protected show(): void {
    const termId = this.form.getRawValue().termId;
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.busy.set(true);
    this.loadError.set(null);
    this.termsClient.getExamResults(termId).subscribe({
      next: (rows) => {
        this.busy.set(false);
        this.results.set(rows);
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.results.set(null);
        this.loadError.set(problemMessages(error)[0]);
      },
    });
  }

  protected print(): void {
    window.print();
  }
}

/** The distinct campuses of a list of terms, by name. */
function uniqueCampuses(terms: readonly ExamTermDto[]): { id: string; name: string }[] {
  const byId = new Map<string, string>();
  for (const term of terms) {
    byId.set(term.campusId, term.campusName);
  }
  return [...byId].map(([id, name]) => ({ id, name }));
}
