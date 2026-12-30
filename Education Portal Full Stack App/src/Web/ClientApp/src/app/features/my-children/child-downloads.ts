import { inject, Injectable, signal } from '@angular/core';
import { problemMessages } from '../../core/http/problem-details';
import { saveDownload } from '../../shared/files/save-file';
import { ChildHomeworkDto, HomeworkFileInfoDto, MyTermResultDto, ParentsClient } from '../../web-api-client';

/** Downloads a child's report card, homework file or worksheet, and says when that failed or there was nothing to save. */
@Injectable()
export class ChildDownloads {
  private readonly parents = inject(ParentsClient);

  readonly error = signal<string | null>(null);

  /** Downloads one published term of the selected child as a report card PDF (EDP-65). */
  reportCard(childId: string, term: MyTermResultDto): void {
    this.error.set(null);
    saveDownload(
      document,
      this.parents.getMyChildResultPdf(childId, term.examTermId),
      `report-card-${term.examTermName}.pdf`,
      (error: unknown) => this.error.set(problemMessages(error)[0]),
    );
  }

  /** Downloads one of the teacher's worksheets for the selected child's homework (EDP-65). */
  worksheet(childId: string, item: ChildHomeworkDto, sheet: HomeworkFileInfoDto): void {
    this.error.set(null);
    saveDownload(
      document,
      this.parents.getMyChildHomeworkWorksheet(childId, item.id, sheet.id),
      sheet.fileName,
      (error: unknown) => this.error.set(problemMessages(error)[0]),
    );
  }

  /** Downloads the newest file the selected child uploaded for a homework (EDP-64). The server refuses a child not linked to the parent. */
  homeworkFile(childId: string, item: ChildHomeworkDto): void {
    this.error.set(null);
    this.parents.getMyChildHomeworkFiles(childId, item.id).subscribe({
      next: (files) => {
        const newest = files[files.length - 1];
        if (!newest) {
          this.error.set($localize`:@@myChildren.homeworkFileEmpty:No file has been uploaded for this homework.`);
          return;
        }
        saveDownload(
          document,
          this.parents.getMyChildHomeworkFile(childId, item.id, newest.id),
          newest.fileName,
          (error: unknown) => this.error.set(problemMessages(error)[0]),
        );
      },
      error: (error: unknown) => this.error.set(problemMessages(error)[0]),
    });
  }
}
