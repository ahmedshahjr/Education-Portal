import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../web-api-client';
import { ImportPreview } from './student-import.logic';

/** Result of a committed import: the batch id and how many students were created. */
export interface ImportCommitResult {
  batchId: string;
  importedCount: number;
  householdsLinked: number;
  enrolmentsCreated: number;
}

/** Sends the import file to the student import endpoints (api/StudentImports). The campus is named in the form. */
@Injectable({ providedIn: 'root' })
export class StudentImportService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL);

  /** The blank template, as a link the browser downloads. */
  templateUrl(): string {
    return `${this.baseUrl}/api/StudentImports/template`;
  }

  /** Checks the file for the campus without saving anything. */
  preview(campusId: string, file: File): Observable<ImportPreview> {
    return this.http.post<ImportPreview>(`${this.baseUrl}/api/StudentImports/preview`, this.form(campusId, file));
  }

  /** Creates every student of the file in one transaction. Refused, with nothing saved, if any row is wrong. */
  commit(campusId: string, file: File): Observable<ImportCommitResult> {
    return this.http.post<ImportCommitResult>(`${this.baseUrl}/api/StudentImports`, this.form(campusId, file));
  }

  private form(campusId: string, file: File): FormData {
    const body = new FormData();
    body.append('CampusId', campusId);
    body.append('File', file, file.name);
    return body;
  }
}
