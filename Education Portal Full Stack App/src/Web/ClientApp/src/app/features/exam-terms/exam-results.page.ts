import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { problemMessages } from '../../core/http/problem-details';
import { DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { ExamResultRowDto, ExamTermsClient } from '../../web-api-client';

/** A result row as the table shows it: the marks of each subject, the subjects not passed, and the total with its percentage. */
interface ResultRow {
  readonly studentId: string;
  readonly studentName: string;
  readonly subjects: string;
  readonly notPassed: string;
  readonly total: string;
}

/**
 * The results of an exam term (EDP-37): one row per student, the approved marks of each subject, and the total. The server
 * shows the results only once the term is published, and says so when it is not.
 */
@Component({
  selector: 'app-exam-results-page',
  imports: [RouterLink, MatButtonModule, MatCardModule, DataTableComponent, PageHeaderComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './exam-results.page.html',
  styleUrl: '../academics/academics.css',
})
export class ExamResultsPage implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly client = inject(ExamTermsClient);

  protected readonly termId = this.route.snapshot.paramMap.get('termId') ?? '';
  protected readonly results = signal<readonly ExamResultRowDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);

  protected readonly rows = computed<readonly ResultRow[]>(() =>
    (this.results() ?? []).map((row) => ({
      studentId: row.studentId,
      studentName: row.studentName,
      subjects: row.subjects.filter((s) => !s.isExempt).map((s) => `${s.subject} ${s.isPending ? '-' : s.obtained + '/' + s.maximum}`).join(', '),
      notPassed: row.subjects.filter((s) => !s.passed && !s.isPending && !s.isExempt).map((s) => s.subject).join(', '),
      total: row.percentage === null ? `${row.total}/${row.maximum}` : `${row.total}/${row.maximum} (${row.percentage}%)`,
    }))
  );

  protected readonly columns: DataTableColumn<ResultRow>[] = [
    { key: 'student', header: $localize`:@@examResults.colStudent:Student`, valueFn: (r) => r.studentName },
    { key: 'subjects', header: $localize`:@@examResults.colSubjects:Subjects`, valueFn: (r) => r.subjects },
    { key: 'notPassed', header: $localize`:@@examResults.colNotPassed:Subjects not passed`, valueFn: (r) => r.notPassed },
    { key: 'total', header: $localize`:@@examResults.colTotal:Total`, valueFn: (r) => r.total },
  ];

  ngOnInit(): void {
    this.client.getExamResults(this.termId).subscribe({
      next: (rows) => this.results.set(rows),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }
}
