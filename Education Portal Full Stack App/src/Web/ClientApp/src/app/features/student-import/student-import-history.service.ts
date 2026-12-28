import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { dateKey } from '../academic-calendar/academic-calendar.logic';
import { API_BASE_URL } from '../../web-api-client';
import { ImportBatch, ImportHistoryFilter } from './student-import-history.logic';

/** Reads the student import history and builds the error report links (api/StudentImports/batches). */
@Injectable({ providedIn: 'root' })
export class StudentImportHistoryService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL);

  /** The imports, newest first, narrowed by the filter. A blank campus means every campus the user may view. */
  batches(filter: ImportHistoryFilter): Observable<ImportBatch[]> {
    let params = new HttpParams();
    if (filter.campusId) {
      params = params.set('campusId', filter.campusId);
    }
    if (filter.outcome) {
      params = params.set('outcome', filter.outcome);
    }
    if (filter.importedFrom) {
      params = params.set('importedFrom', dateKey(filter.importedFrom));
    }
    if (filter.importedTo) {
      params = params.set('importedTo', dateKey(filter.importedTo));
    }

    return this.http.get<ImportBatch[]>(`${this.baseUrl}/api/StudentImports/batches`, { params });
  }

  /** The error report of one import, as a link the browser downloads. */
  errorReportUrl(batchId: string): string {
    return `${this.baseUrl}/api/StudentImports/batches/${batchId}/errors`;
  }
}
