import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { firstValueFrom, forkJoin } from 'rxjs';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { HttpErrorResponse } from '@angular/common/http';
import { problemMessages } from '../../core/http/problem-details';
import { MatTableModule } from '@angular/material/table';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { ToastService } from '../../shared/services/toast.service';
import { CampusDto, CampusesClient, ClassOfferingsClient, CountryPacksClient } from '../../web-api-client';
import { canCommitImport, ImportFileProblem, ImportPreview, importErrorsCsv, importFileProblem } from './student-import.logic';
import { checkImportRows, fileErrorMessage, ImportRules } from './student-import.rules';
import { ImportFileError, readImportRows } from './student-import.rows';
import { ImportCommitResult, StudentImportService } from './student-import.service';

/**
 * Bulk student import (EDP-32): choose the campus and an .xlsx file, check it, see every row that is wrong, then import
 * the whole file at once. Nothing is saved until the check passes; the server checks again before it saves.
 */
@Component({
  selector: 'app-student-import-page',
  imports: [MatTableModule, MatButtonModule, MatCardModule, MatFormFieldModule, MatSelectModule, PageHeaderComponent],
  templateUrl: './student-import.page.html',
  styleUrl: './student-import.page.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StudentImportPage {
  private readonly importer = inject(StudentImportService);
  private readonly campuses = inject(CampusesClient);
  private readonly toast = inject(ToastService);
  private readonly offerings = inject(ClassOfferingsClient);
  private readonly packs = inject(CountryPacksClient);

  readonly templateUrl = this.importer.templateUrl();
  readonly campusList = signal<CampusDto[]>([]);
  readonly campusId = signal('');
  readonly file = signal<File | null>(null);
  readonly fileProblem = signal<ImportFileProblem | null>(null);
  readonly preview = signal<ImportPreview | null>(null);
  readonly busy = signal(false);
  readonly fileError = signal<string | null>(null);
  readonly committed = signal<ImportCommitResult | null>(null);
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

  /**
   * Reads the file and checks every row here first, against the school's rules. A file with a wrong row is not sent: its
   * rows are shown at once. A file that passes is checked by the server too, which decides the save.
   */
  check(): void {
    const file = this.file();
    if (!file || this.fileProblem() !== null || !this.campusId()) {
      return;
    }

    const campusId = this.campusId();
    this.busy.set(true);
    this.fileError.set(null);
    this.preview.set(null);
    readImportRows(file)
      .then(async (rows) => {
        const { offerings, pack } = await firstValueFrom(
          forkJoin({
            offerings: this.offerings.getClassOfferings(undefined),
            pack: this.packs.getCurrentSchoolCountryPack(),
          }),
        );
        const rules: ImportRules = {
          today: new Date().toISOString().slice(0, 10),
          documents: pack?.identityDocuments ?? [],
          campusId,
          offerings: offerings.map((o) => ({ campusId: o.campusId, level: o.level })),
          campusCode: this.campusList().find((c) => c.id === campusId)?.code ?? '',
        };
        return checkImportRows(rows, rules);
      })
      .then((local) => {
        if (local.errors.length > 0) {
          this.preview.set(local);
          this.busy.set(false);
          return;
        }

        this.importer.preview(campusId, file).subscribe({
          next: (result) => {
            this.preview.set(result);
            this.busy.set(false);
          },
          error: (problem: unknown) => {
            this.busy.set(false);
            this.showRefusal(problem);
          },
        });
      })
      .catch((problem: unknown) => {
        this.busy.set(false);
        if (problem instanceof ImportFileError) {
          this.fileError.set(fileErrorMessage(problem));
          return;
        }
        this.toast.error(problem);
      });
  }

  importAll(): void {
    const file = this.file();
    if (!file || !this.canCommit()) {
      return;
    }

    this.busy.set(true);
    this.fileError.set(null);
    this.importer.commit(this.campusId(), file).subscribe({
      next: (result) => {
        this.committed.set(result);
        this.preview.set(null);
        this.file.set(null);
        this.busy.set(false);
      },
      error: (problem: unknown) => {
        this.busy.set(false);
        this.showRefusal(problem);
      },
    });
  }

  /** Saves the row problems of the check as a file, to fix them away from the screen. */
  downloadErrors(): void {
    const errors = this.preview()?.errors ?? [];
    const header = [
      $localize`:@@import.row:Row`,
      $localize`:@@import.column:Column`,
      $localize`:@@import.message:Problem`,
    ];
    const url = URL.createObjectURL(new Blob([importErrorsCsv(header, errors)], { type: 'text/csv;charset=utf-8' }));
    const link = document.createElement('a');
    link.href = url;
    link.download = 'student-import-errors.csv';
    link.click();
    URL.revokeObjectURL(url);
  }

  /** Shows why the server refused the file, next to the file picker. */
  private showRefusal(problem: unknown): void {
    if (!(problem instanceof HttpErrorResponse)) {
      this.toast.error(problem);
      return;
    }

    const body = typeof problem.error === 'string' ? problem.error : JSON.stringify(problem.error);
    this.fileError.set(problemMessages({ status: problem.status, response: body }).join(' '));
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
