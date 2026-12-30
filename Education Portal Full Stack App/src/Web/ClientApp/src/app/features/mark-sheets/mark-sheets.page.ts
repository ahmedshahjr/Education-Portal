import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal, TemplateRef, viewChild } from '@angular/core';
import { RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { LocalDatePipe } from '../../core/i18n/local-date.pipe';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge/status-badge.component';
import { MarkSheetListItemDto, MarkSheetsClient } from '../../web-api-client';
import { markSheetStatusLabel, markSheetStatusTone } from '../exam-terms/exam-labels';
import { classSectionsLabel } from './mark-sheets.logic';

/**
 * Every mark sheet of the campuses the user may see, across exam terms (EDP-36), so a principal finds the sheets that wait for
 * review without opening each term. The server decides which campuses are listed; the column headers filter the rows here.
 */
@Component({
  selector: 'app-mark-sheets-page',
  imports: [
    RouterLink,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatSelectModule,
    LocalDatePipe,
    DataTableComponent,
    PageHeaderComponent,
    StatusBadgeComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './mark-sheets.page.html',
  styleUrl: '../academics/academics.css',
})
export class MarkSheetsPage implements OnInit {
  private readonly client = inject(MarkSheetsClient);

  protected readonly sheets = signal<readonly MarkSheetListItemDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly statusLabel = markSheetStatusLabel;
  protected readonly statusTone = markSheetStatusTone;

  private readonly submittedCell = viewChild.required<TemplateRef<DataTableCellContext<MarkSheetListItemDto>>>('submittedCell');
  private readonly statusCell = viewChild.required<TemplateRef<DataTableCellContext<MarkSheetListItemDto>>>('statusCell');
  private readonly actionsCell = viewChild.required<TemplateRef<DataTableCellContext<MarkSheetListItemDto>>>('actionsCell');

  protected readonly columns = computed<DataTableColumn<MarkSheetListItemDto>[]>(() => [
    { key: 'term', filter: true, header: $localize`:@@markSheets.colTerm:Exam term`, valueFn: (r) => `${r.termName} (${r.academicYear})` },
    { key: 'campus', filter: true, header: $localize`:@@examTerms.colCampus:Campus`, valueFn: (r) => r.campusName },
    { key: 'class', filter: true, header: $localize`:@@markSheets.colClass:Class and sections`, valueFn: classSectionsLabel },
    { key: 'subject', filter: true, header: $localize`:@@markSheets.colSubject:Subject`, valueFn: (r) => r.courseName },
    { key: 'teacher', filter: true, header: $localize`:@@markSheets.colTeacher:Teacher`, valueFn: (r) => r.teacherName },
    { key: 'submittedBy', header: $localize`:@@markSheets.colSubmittedBy:Submitted by`, valueFn: (r) => this.submitter(r), cell: this.submittedCell() },
    { key: 'status', filter: true, header: $localize`:@@examTerms.colStatus:Status`, valueFn: (r) => markSheetStatusLabel(r.status), cell: this.statusCell() },
    { key: 'actions', header: $localize`:@@common.actions:Actions`, sortable: false, cell: this.actionsCell() },
  ]);

  ngOnInit(): void {
    this.client.getMarkSheetList().subscribe({
      next: (sheets) => this.sheets.set(sheets),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  /** Narrows the list. A new campus or year clears the term, because the term chosen before may not belong to it. */
  /** Who sent the sheet. An administrator's account belongs to no person, so it has no name to show. */
  protected submitter(row: MarkSheetListItemDto): string {
    if (row.submittedAt == null) {
      return '';
    }
    return row.submittedByName ?? $localize`:@@markSheets.administrator:Administrator`;
  }

  protected historyLabel(row: MarkSheetListItemDto): string {
    return $localize`:@@markSheets.openHistory:See the history of the mark sheet of ${row.courseName}:INTERPOLATION:`;
  }

  protected openLabel(row: MarkSheetListItemDto): string {
    return $localize`:@@markSheets.openSheet:Open the mark sheet of ${row.courseName}:INTERPOLATION:`;
  }
}
