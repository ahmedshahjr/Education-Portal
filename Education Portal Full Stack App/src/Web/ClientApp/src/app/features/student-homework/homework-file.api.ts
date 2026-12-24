import { HttpClient, HttpResponse } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../web-api-client';

/**
 * Sends and fetches a student's homework files (EDP-61). The generated client cannot send a multipart form or read a download, so
 * these two calls use HttpClient directly. They use the same base URL, and the antiforgery interceptor adds the token to the upload.
 */
@Injectable({ providedIn: 'root' })
export class HomeworkFileApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL, { optional: true }) ?? '';

  /** Uploads one more file for the assignment. The server checks the count, the size and the type again. */
  upload(assignmentId: string, file: File): Observable<unknown> {
    const form = new FormData();
    form.append('File', file, file.name);
    return this.http.post(`${this.baseUrl}/api/StudentPortal/me/homework/${encodeURIComponent(assignmentId)}/file`, form);
  }

  /** Fetches one of the student's own files for the assignment as a download. */
  download(assignmentId: string, fileId: string): Observable<HttpResponse<Blob>> {
    return this.http.get(
      `${this.baseUrl}/api/StudentPortal/me/homework/${encodeURIComponent(assignmentId)}/files/${encodeURIComponent(fileId)}`,
      { observe: 'response', responseType: 'blob' },
    );
  }
}

/** The file name the server sent in Content-Disposition, or a name built from the content type. */
export function downloadFileName(response: HttpResponse<Blob>): string {
  const header = response.headers.get('Content-Disposition') ?? '';
  const match = /filename\*?=(?:UTF-8'')?"?([^";]+)"?/i.exec(header);
  if (match) {
    try {
      return decodeURIComponent(match[1]);
    } catch {
      return match[1];
    }
  }
  const extension = {
    'application/pdf': 'pdf',
    'image/png': 'png',
    'image/jpeg': 'jpg',
    'image/webp': 'webp',
    'application/vnd.openxmlformats-officedocument.wordprocessingml.document': 'docx',
  }[response.body?.type ?? ''] ?? 'bin';
  return `homework.${extension}`;
}

/** Saves a downloaded file through a temporary link, then frees the object URL. */
export function saveDownload(blob: Blob, fileName: string): void {
  const url = URL.createObjectURL(blob);
  const link = document.createElement('a');
  link.href = url;
  link.download = fileName;
  link.click();
  URL.revokeObjectURL(url);
}
