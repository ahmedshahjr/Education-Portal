import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal, TemplateRef, viewChild } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { MODULE_CODES } from '../../core/modules/modules.service';
import { RightsService } from '../../core/rights/rights.service';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { BadgeTone, StatusBadgeComponent } from '../../shared/components/status-badge/status-badge.component';
import { gradeText, overallResult, percentageText, subjectMarks } from '../../shared/exams/exam-result-labels';
import { saveDownload } from '../../shared/files/save-file';
import { AccessRight, ExamResultRowDto, ExamTermsClient } from '../../web-api-client';
import { classSectionOf, classSectionsOf, filterByClassSection, filterByResult, ResultFilter } from '../exam-reports/exam-reports.logic';
import { classSectionLabel } from '../school-page/school-page.labels';

/**
 * The results of an exam term (EDP-37): one row per student with their numbers, class, marks, percentage, grade, result and
 * attendance, narrowed by class and by pass or fail. A user with the Export right downloads the report card of a row, all report
 * cards or the broadsheet. The server shows the results only once the term is published, and says so when it is not.
 */
@Component({
  selector: 'app-exam-results-page',
  imports: [
    RouterLink,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatSelectModule,
    DataTableComponent,
    PageHeaderComponent,
    StatusBadgeComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './exam-results.page.html',
  styleUrl: '../academics/academics.css',
})
export class ExamResultsPage implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly client = inject(ExamTermsClient);
  private readonly rights = inject(RightsService);

  protected readonly termId = this.route.snapshot.paramMap.get('termId') ?? '';
  protected readonly results = signal<readonly ExamResultRowDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly downloadError = signal<string | null>(null);

  protected readonly classSections = computed(() => classSectionsOf(this.results() ?? []));
  protected readonly classSection = signal('');
  protected readonly resultFilter = signal<ResultFilter>('all');
  protected readonly rows = computed(() =>
    filterByResult(filterByClassSection(this.results() ?? [], this.classSection()), this.resultFilter())
  );

  protected readonly overallResult = overallResult;
  protected readonly canExport = computed(() => this.rights.can(MODULE_CODES.exams, AccessRight.Export));

  private readonly resultCell = viewChild.required<TemplateRef<DataTableCellContext<ExamResultRowDto>>>('resultCell');
  private readonly actionsCell = viewChild.required<TemplateRef<DataTableCellContext<ExamResultRowDto>>>('actionsCell');

  protected readonly columns = computed<DataTableColumn<ExamResultRowDto>[]>(() => [
    { key: 'roll', header: $localize`:@@examTerms.colRoll:Roll #`, valueFn: (r) => r.rollNumber },
    { key: 'admission', header: $localize`:@@examTerms.colAdmission:Admission #`, valueFn: (r) => r.admissionNumber },
    { key: 'student', header: $localize`:@@examResults.colStudent:Student`, valueFn: (r) => r.studentName },
    { key: 'class', header: $localize`:@@examReports.classSection:Class and section`, valueFn: (r) => classSectionLabel(r.classLevel, r.sectionName) },
    {
      key: 'subjects',
      header: $localize`:@@examResults.colSubjects:Subjects`,
      valueFn: (r) => r.subjects.map((s) => `${s.subject} ${subjectMarks(s)}`).join(', '),
    },
    { key: 'total', header: $localize`:@@examResults.colTotal:Total`, valueFn: (r) => `${r.total}/${r.maximum}` },
    { key: 'percentage', header: $localize`:@@examReports.colPercentage:Percentage`, valueFn: (r) => percentageText(r) },
    { key: 'grade', header: $localize`:@@examReports.colGrade:Grade (points)`, valueFn: (r) => gradeText(r) },
    { key: 'result', header: $localize`:@@examReports.colResult:Result`, valueFn: (r) => overallResult(r), cell: this.resultCell() },
    {
      key: 'attendance',
      header: $localize`:@@examReports.attendance:Attendance`,
      valueFn: (r) => (r.attendancePercentage == null ? '' : `${r.attendancePercentage}%`),
    },
    { key: 'actions', header: $localize`:@@common.actions:Actions`, sortable: false, cell: this.actionsCell() },
  ]);

  ngOnInit(): void {
    this.client.getExamResults(this.termId).subscribe({
      next: (rows) => this.results.set(rows),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  protected resultTone(row: ExamResultRowDto): BadgeTone {
    if (row.passed == null) {
      return 'warning';
    }
    return row.passed ? 'success' : 'error';
  }

  protected previewLabel(row: ExamResultRowDto): string {
    return $localize`:@@examResults.previewOf:Preview the report card of ${row.studentName}:INTERPOLATION:`;
  }

  protected downloadCard(row: ExamResultRowDto): void {
    this.save(this.client.getExamTermResultPdf(this.termId, row.studentId), `report-card-${row.studentName}.pdf`);
  }

  protected downloadReportCards(): void {
    const chosen = classSectionOf(this.results() ?? [], this.classSection());
    this.save(this.client.getExamTermReportCards(this.termId, chosen?.classLevel, chosen?.sectionName ?? undefined), `report-cards-${this.termId}.zip`);
  }

  protected downloadBroadsheet(): void {
    const chosen = classSectionOf(this.results() ?? [], this.classSection());
    this.save(this.client.getExamTermBroadsheet(this.termId, chosen?.classLevel, chosen?.sectionName ?? undefined), `broadsheet-${this.termId}.csv`);
  }

  private save(download: Parameters<typeof saveDownload>[1], fileName: string): void {
    this.downloadError.set(null);
    saveDownload(document, download, fileName, (error: unknown) => this.downloadError.set(problemMessages(error)[0]));
  }
}
