import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { LocalDatePipe } from '../../core/i18n/local-date.pipe';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { ToastService } from '../../shared/services/toast.service';
import { CampusDto, CampusesClient } from '../../web-api-client';
import { hasErrorReport, ImportBatch, ImportHistoryFilter, ImportOutcome, isImportRangeValid } from './student-import-history.logic';
import { StudentImportHistoryService } from './student-import-history.service';

/**
 * The history of student imports (EDP-32): every commit, completed or failed, with its batch id, its uploader and its
 * counts. It can be narrowed by campus, status and the day it was imported. A failed import can be downloaded as an error
 * report, so the rows to fix are known after the attempt has been answered.
 */
@Component({
  selector: 'app-student-import-history-page',
  imports: [
    LocalDatePipe,
    MatButtonModule,
    MatCardModule,
    MatDatepickerModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatTableModule,
    PageHeaderComponent,
  ],
  providers: [provideNativeDateAdapter()],
  templateUrl: './student-import-history.page.html',
  styleUrl: './student-import-history.page.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StudentImportHistoryPage {
  private readonly history = inject(StudentImportHistoryService);
  private readonly campuses = inject(CampusesClient);
  private readonly toast = inject(ToastService);

  readonly columns = ['batchId', 'importedAt', 'campus', 'uploadedBy', 'rows', 'imported', 'errors', 'outcome', 'report'];
  readonly campusList = signal<CampusDto[]>([]);
  readonly campusId = signal('');
  readonly outcome = signal<ImportOutcome | ''>('');
  readonly importedFrom = signal<Date | null>(null);
  readonly importedTo = signal<Date | null>(null);
  readonly batches = signal<ImportBatch[]>([]);
  readonly loading = signal(true);
  readonly rangeInvalid = computed(() => !isImportRangeValid(this.importedFrom(), this.importedTo()));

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

  filterByOutcome(outcome: ImportOutcome | ''): void {
    this.outcome.set(outcome);
    this.load();
  }

  setImportedFrom(day: Date | null): void {
    this.importedFrom.set(day);
    this.load();
  }

  setImportedTo(day: Date | null): void {
    this.importedTo.set(day);
    this.load();
  }

  campusName(campusId: string): string {
    return this.campusList().find((campus) => campus.id === campusId)?.name ?? '';
  }

  outcomeLabel(outcome: ImportOutcome): string {
    return outcome === 'Imported'
      ? $localize`:@@history.outcomeImported:Completed`
      : $localize`:@@history.outcomeRefused:Failed`;
  }

  hasReport(batch: ImportBatch): boolean {
    return hasErrorReport(batch);
  }

  reportUrl(batch: ImportBatch): string {
    return this.history.errorReportUrl(batch.batchId);
  }

  private load(): void {
    // The server refuses a reversed range, so the list keeps its last result until the range is valid again.
    if (this.rangeInvalid()) {
      return;
    }
    const filter: ImportHistoryFilter = {
      campusId: this.campusId(),
      outcome: this.outcome(),
      importedFrom: this.importedFrom(),
      importedTo: this.importedTo(),
    };
    this.loading.set(true);
    this.history.batches(filter).subscribe({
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
