import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { ToastService } from '../../shared/services/toast.service';
import { CampusDto, CampusesClient } from '../../web-api-client';
import { canCommitImport, ImportFileProblem, ImportPreview, importFileProblem } from './student-import.logic';
import { StudentImportService } from './student-import.service';

/**
 * Bulk student import (EDP-32): choose the campus and an .xlsx file, check it, see every row that is wrong, then import
 * the whole file at once. Nothing is saved until the check passes; the server checks again before it saves.
 */
@Component({
  selector: 'app-student-import-page',
  imports: [MatButtonModule, MatCardModule, MatFormFieldModule, MatSelectModule, PageHeaderComponent],
  templateUrl: './student-import.page.html',
  styleUrl: './student-import.page.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StudentImportPage {
  private readonly importer = inject(StudentImportService);
  private readonly campuses = inject(CampusesClient);
  private readonly toast = inject(ToastService);

  readonly templateUrl = this.importer.templateUrl();
  readonly campusList = signal<CampusDto[]>([]);
  readonly campusId = signal('');
  readonly file = signal<File | null>(null);
  readonly fileProblem = signal<ImportFileProblem | null>(null);
  readonly preview = signal<ImportPreview | null>(null);
  readonly busy = signal(false);
  readonly committed = signal<number | null>(null);
  readonly canCommit = computed(() => canCommitImport(this.preview(), this.campusId()));

  constructor() {
    this.campuses.getCampuses().subscribe({
      next: (campuses) => this.campusList.set(campuses),
      error: (problem: unknown) => this.toast.error(problem),
    });
  }

  chooseFile(event: Event): void {
    const input = event.target as HTMLInputElement;
    const chosen = input.files?.[0] ?? null;
    this.preview.set(null);
    this.committed.set(null);
    this.file.set(chosen);
    this.fileProblem.set(chosen ? importFileProblem(chosen) : null);
  }

  check(): void {
    const file = this.file();
    if (!file || this.fileProblem() !== null || !this.campusId()) {
      return;
    }

    this.busy.set(true);
    this.importer.preview(this.campusId(), file).subscribe({
      next: (result) => {
        this.preview.set(result);
        this.busy.set(false);
      },
      error: (problem: unknown) => {
        this.busy.set(false);
        this.toast.error(problem);
      },
    });
  }

  importAll(): void {
    const file = this.file();
    if (!file || !this.canCommit()) {
      return;
    }

    this.busy.set(true);
    this.importer.commit(this.campusId(), file).subscribe({
      next: (result) => {
        this.committed.set(result.importedCount);
        this.preview.set(null);
        this.file.set(null);
        this.busy.set(false);
      },
      error: (problem: unknown) => {
        this.busy.set(false);
        this.toast.error(problem);
      },
    });
  }

  /** The message for a file the client refused before sending it. */
  fileProblemText(problem: ImportFileProblem): string {
    switch (problem) {
      case 'type':
        return $localize`:@@import.fileType:Choose an Excel workbook (.xlsx).`;
      case 'empty':
        return $localize`:@@import.fileEmpty:The file is empty.`;
      case 'size':
        return $localize`:@@import.fileSize:The file is larger than 5 MB.`;
    }
  }
}
