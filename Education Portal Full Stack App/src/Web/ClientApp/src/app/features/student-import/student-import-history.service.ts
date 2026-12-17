import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../web-api-client';
import { ImportBatch } from './student-import-history.logic';

/** Reads the student import history and builds the error report links (api/StudentImports/batches). */
@Injectable({ providedIn: 'root' })
export class StudentImportHistoryService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL);

  /** The imports, newest first. An empty campus means every campus the user may view. */
  batches(campusId: string): Observable<ImportBatch[]> {
    let params = new HttpParams();
    if (campusId) {
      params = params.set('campusId', campusId);
    }

    return this.http.get<ImportBatch[]>(`${this.baseUrl}/api/StudentImports/batches`, { params });
  }

  /** The error report of one import, as a link the browser downloads. */
  errorReportUrl(batchId: string): string {
    return `${this.baseUrl}/api/StudentImports/batches/${batchId}/errors`;
  }
}
