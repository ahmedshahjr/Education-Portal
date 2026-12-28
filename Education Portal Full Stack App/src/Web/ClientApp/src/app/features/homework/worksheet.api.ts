import { HttpClient, HttpResponse } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../web-api-client';

/**
 * Attaches a worksheet to a homework (a teacher) and downloads one (a student, EDP-64). The generated client cannot send a multipart
 * form or read a download, so these two calls use HttpClient directly, as the homework file calls do. The antiforgery interceptor adds
 * the token to the upload.
 */
@Injectable({ providedIn: 'root' })
export class WorksheetApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL, { optional: true }) ?? '';

  /** Attaches one worksheet to the homework. The server checks the count, the size, the type and the scan again. */
  upload(assignmentId: string, file: File): Observable<unknown> {
    const form = new FormData();
    form.append('File', file, file.name);
    return this.http.post(`${this.baseUrl}/api/Assignments/${encodeURIComponent(assignmentId)}/worksheets`, form);
  }

  /** Fetches one worksheet of the student's own class's homework as a download. */
  download(assignmentId: string, worksheetId: string): Observable<HttpResponse<Blob>> {
    return this.http.get(
      `${this.baseUrl}/api/StudentPortal/me/homework/${encodeURIComponent(assignmentId)}/worksheets/${encodeURIComponent(worksheetId)}`,
      { observe: 'response', responseType: 'blob' },
    );
  }
}
