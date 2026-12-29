import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { BrandingService } from '../../core/branding/branding.service';
import { MODULE_CODES } from '../../core/modules/modules.service';
import { RightsService } from '../../core/rights/rights.service';
import { problemMessages } from '../../core/http/problem-details';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { saveDownload } from '../../shared/files/save-file';
import { AccessRight, ExamResultRowDto, ExamTermDto, ExamTermsClient } from '../../web-api-client';
import { gradeText, overallResult, percentageText, subjectMarks, subjectResult } from '../../shared/exams/exam-result-labels';
import { classSectionLabel } from '../school-page/school-page.labels';
import { academicYearsOf, classSectionOf, classSectionsOf, filterByClassSection, filterByResult, publishedTerms, ResultFilter, termsOfYear } from './exam-reports.logic';

/** Which printed layout the page shows: one report card per student, or the class broadsheet with every subject in one table. */
export type PrintLayout = 'cards' | 'broadsheet';

/** One row of the broadsheet: the marks of each subject by its name, then the total, percentage, grade and result. */
export interface BroadsheetRow {
  readonly rollNumber: string;
  readonly admissionNumber: string;
  readonly studentName: string;
  readonly marks: ReadonlyMap<string, string>;
  readonly total: string;
  readonly percentage: string;
  readonly grade: string;
  readonly result: string;
}

/**
 * Printable exam results (EDP-37): the report cards of a published term, one per student, or the broadsheet with every
 * subject in one table. Pages are printed from the browser (Print, or Save as PDF); a single report card can also be downloaded
 * as a PDF. The results come from the server, which shows them only once the term is published, so the page shows the server's
 * answer when it is not. The campus, academic year and pass or fail choices narrow the list.
 */
@Component({
  selector: 'app-exam-reports-page',
  imports: [MatTableModule, ReactiveFormsModule, MatButtonModule, MatCardModule, MatFormFieldModule, MatSelectModule, PageHeaderComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './exam-reports.page.html',
  styleUrl: './exam-reports.css',
})
export class ExamReportsPage implements OnInit {
  private readonly termsClient = inject(ExamTermsClient);
  private readonly route = inject(ActivatedRoute);
  /** The one report card asked for by the results list's Preview action; empty shows every student. */
  protected readonly previewStudentId = signal('');
  protected readonly branding = inject(BrandingService);
  protected readonly rights = inject(RightsService);

  /** Every published term the user may see (an unpublished one has no results); the campus filter is applied by the server, the year filter here. */
  protected readonly terms = signal<readonly ExamTermDto[]>([]);
  protected readonly results = signal<readonly ExamResultRowDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly busy = signal(false);
  protected readonly pdfError = signal<string | null>(null);

  protected readonly dashLabel = '—';
  protected readonly subjectMarks = subjectMarks;
  protected readonly subjectResult = subjectResult;
  protected readonly overallResult = overallResult;
  protected readonly percentageText = percentageText;
  protected readonly gradeText = gradeText;
  protected readonly classLabel = (row: ExamResultRowDto): string => classSectionLabel(row.classLevel, row.sectionName);
  protected readonly downloadLabel = $localize`:@@examReports.downloadPdf:Download PDF`;
  protected readonly zipLabel = $localize`:@@examReports.downloadZip:Download report cards (ZIP)`;
  protected readonly csvLabel = $localize`:@@examReports.exportCsv:Export broadsheet (CSV)`;

  protected readonly form = inject(FormBuilder).nonNullable.group({
    campusId: [''],
    termId: ['', Validators.required],
    layout: ['cards' as PrintLayout, Validators.required],
  });

  /** The campuses of the terms the user may see, for the campus filter (EDP-10). */
  protected readonly campuses = signal<readonly { id: string; name: string }[]>([]);
  protected readonly allCampusesLabel = $localize`:@@examReports.allCampuses:All campuses`;
  protected readonly campusLabel = $localize`:@@examReports.colCampus:Campus`;

  /** The academic years of the terms, and the year chosen (empty for every year). */
  protected readonly academicYears = computed(() => academicYearsOf(this.terms()));
  protected readonly allYearsLabel = $localize`:@@examReports.allYears:All years`;
  protected readonly yearLabel = $localize`:@@examReports.colYear:Academic year`;
  protected readonly academicYear = signal('');

  /** The terms that match the chosen academic year. */
  protected readonly visibleTerms = computed(() => termsOfYear(this.terms(), this.academicYear()));

  protected readonly resultFilter = signal<ResultFilter>('all');
  protected readonly resultLabelAll = $localize`:@@examReports.resultAll:All students`;
  protected readonly resultLabelPassed = $localize`:@@examReports.resultPassed:Passed only`;
  protected readonly resultLabelFailed = $localize`:@@examReports.resultFailed:Not passed only`;
  protected readonly resultFilterLabel = $localize`:@@examReports.colPassFail:Pass or fail`;

  protected readonly selectedTerm = computed(() => this.terms().find((t) => t.id === this.form.getRawValue().termId) ?? null);

  /** The classes and sections of the results, and the one chosen (empty for all). */
  protected readonly classSections = computed(() => classSectionsOf(this.results() ?? []));
  protected readonly classSection = signal('');

  /** The students shown: the results narrowed by the class and section, and by the pass or fail choice. */
  protected readonly shownRows = computed<readonly ExamResultRowDto[]>(() =>
    filterByResult(filterByClassSection(this.results() ?? [], this.classSection()), this.resultFilter())
      .filter((row) => this.previewStudentId() === '' || row.studentId === this.previewStudentId())
  );

  /** The subjects in the order they first appear, so the broadsheet columns follow the results. */
  protected readonly subjects = computed<readonly string[]>(() => {
    const names: string[] = [];
    for (const row of this.shownRows()) {
      for (const subject of row.subjects) {
        if (!names.includes(subject.subject)) {
          names.push(subject.subject);
        }
      }
    }
    return names;
  });

  /** The columns of the broadsheet table: the student, one per subject, then the totals. */
  protected readonly broadsheetColumns = computed<string[]>(() => [
    'roll',
    'admission',
    'student',
    ...this.subjects().map((subject) => `subject-${subject}`),
    'total',
    'percentage',
    'grade',
    'result',
  ]);

  protected readonly broadsheet = computed<readonly BroadsheetRow[]>(() =>
    this.shownRows().map((row) => ({
      rollNumber: row.rollNumber ?? '',
      admissionNumber: row.admissionNumber ?? '',
      studentName: row.studentName,
      marks: new Map(row.subjects.map((s) => [s.subject, subjectMarks(s)])),
      total: `${row.total}/${row.maximum}`,
      percentage: percentageText(row),
      grade: gradeText(row),
      result: overallResult(row),
    }))
  );

  ngOnInit(): void {
    this.termsClient.getExamTerms(undefined).subscribe({
      next: (terms) => {
        this.terms.set(publishedTerms(terms));
        this.campuses.set(uniqueCampuses(this.terms()));
        this.openPreview();
      },
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  /** Shows the report card named by the address: `?term=…&student=…`. */
  private openPreview(): void {
    const query = this.route.snapshot.queryParamMap;
    const termId = query.get('term');
    if (termId === null || !this.terms().some((term) => term.id === termId)) {
      return;
    }
    this.previewStudentId.set(query.get('student') ?? '');
    this.form.patchValue({ termId });
    this.show();
  }

  /** Narrows the terms to one campus; the server checks the user may see it. An empty choice lists every campus. */
  protected onCampusChange(): void {
    this.previewStudentId.set('');
    const campusId = this.form.getRawValue().campusId;
    this.form.patchValue({ termId: '' });
    this.results.set(null);
    this.termsClient.getExamTerms(campusId || undefined).subscribe({
      next: (terms) => this.terms.set(publishedTerms(terms)),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  /** Narrows the term list to one academic year; a term of another year is no longer chosen. */
  protected onYearChange(year: string): void {
    this.previewStudentId.set('');
    this.academicYear.set(year);
    this.form.patchValue({ termId: '' });
    this.results.set(null);
  }

  protected onResultFilterChange(filter: ResultFilter): void {
    this.resultFilter.set(filter);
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
        this.classSection.set('');
        this.results.set(rows);
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.results.set(null);
        this.loadError.set(problemMessages(error)[0]);
      },
    });
  }

  /** Downloads one student's report card of the chosen term as a PDF (EDP-37). */
  protected downloadCard(row: ExamResultRowDto): void {
    this.pdfError.set(null);
    const termId = this.form.getRawValue().termId;
    saveDownload(
      document,
      this.termsClient.getExamTermResultPdf(termId, row.studentId),
      `report-card-${row.studentName}.pdf`,
      (error: unknown) => this.pdfError.set(problemMessages(error)[0]),
    );
  }

  /** Only a user with the Export right on the term's campus sees the batch downloads (fails closed without it). */
  protected canExport(): boolean {
    return this.rights.can(MODULE_CODES.exams, AccessRight.Export);
  }

  /** Downloads a ZIP with one report card per student of the published term (EDP-37). */
  protected downloadReportCards(): void {
    const chosen = classSectionOf(this.results() ?? [], this.classSection());
    this.pdfError.set(null);
    const termId = this.form.getRawValue().termId;
    saveDownload(document, this.termsClient.getExamTermReportCards(termId, chosen?.classLevel, chosen?.sectionName ?? undefined), `report-cards-${termId}.zip`, (error: unknown) =>
      this.pdfError.set(problemMessages(error)[0])
    );
  }

  /** Downloads the class broadsheet of the published term as CSV (EDP-37). */
  protected downloadBroadsheet(): void {
    const chosen = classSectionOf(this.results() ?? [], this.classSection());
    this.pdfError.set(null);
    const termId = this.form.getRawValue().termId;
    saveDownload(document, this.termsClient.getExamTermBroadsheet(termId, chosen?.classLevel, chosen?.sectionName ?? undefined), `broadsheet-${termId}.csv`, (error: unknown) =>
      this.pdfError.set(problemMessages(error)[0])
    );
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
