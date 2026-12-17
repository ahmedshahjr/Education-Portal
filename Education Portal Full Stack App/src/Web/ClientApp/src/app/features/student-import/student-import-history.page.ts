import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { LocalDatePipe } from '../../core/i18n/local-date.pipe';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { ToastService } from '../../shared/services/toast.service';
import { CampusDto, CampusesClient } from '../../web-api-client';
import { hasErrorReport, ImportBatch, ImportOutcome } from './student-import-history.logic';
import { StudentImportHistoryService } from './student-import-history.service';

/**
 * The history of student imports (EDP-32): every commit, imported or refused, with its counts. A refused import can be
 * downloaded as an error report, so the rows to fix are known after the attempt has been answered.
 */
@Component({
  selector: 'app-student-import-history-page',
  imports: [LocalDatePipe, MatButtonModule, MatCardModule, MatFormFieldModule, MatSelectModule, MatTableModule, PageHeaderComponent],
  templateUrl: './student-import-history.page.html',
  styleUrl: './student-import-history.page.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StudentImportHistoryPage {
  private readonly history = inject(StudentImportHistoryService);
  private readonly campuses = inject(CampusesClient);
  private readonly toast = inject(ToastService);

  readonly columns = ['importedAt', 'campus', 'rows', 'imported', 'errors', 'outcome', 'report'];
  readonly campusList = signal<CampusDto[]>([]);
  readonly campusId = signal('');
  readonly batches = signal<ImportBatch[]>([]);
  readonly loading = signal(true);

  constructor() {
    this.campuses.getCampuses().subscribe({
      next: (campuses) => this.campusList.set(campuses),
      error: (problem: unknown) => this.toast.error(problem),
    });
    this.load();
  }

  /** Reloads the history for the campus chosen in the filter (or every campus when none is chosen). */
  filterBy(campusId: string): void {
    this.campusId.set(campusId);
    this.load();
  }

  campusName(campusId: string): string {
    return this.campusList().find((campus) => campus.id === campusId)?.name ?? '';
  }

  outcomeLabel(outcome: ImportOutcome): string {
    return outcome === 'Imported'
      ? $localize`:@@history.outcomeImported:Imported`
      : $localize`:@@history.outcomeRefused:Refused, nothing saved`;
  }

  hasReport(batch: ImportBatch): boolean {
    return hasErrorReport(batch);
  }

  reportUrl(batch: ImportBatch): string {
    return this.history.errorReportUrl(batch.batchId);
  }

  private load(): void {
    this.loading.set(true);
    this.history.batches(this.campusId()).subscribe({
      next: (batches) => {
        this.batches.set(batches);
        this.loading.set(false);
      },
      error: (problem: unknown) => {
        this.loading.set(false);
        this.toast.error(problem);
      },
    });
  }
}
