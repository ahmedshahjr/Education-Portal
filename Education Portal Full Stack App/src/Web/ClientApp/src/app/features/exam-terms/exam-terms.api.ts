import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../web-api-client';

/** One paper as the create call sends it. The date is a calendar date (`yyyy-MM-dd`), not a time. */
export interface CreateExamPaperRequest {
  examTermId: string;
  courseId: string;
  paperDate: string;
  maximumMarks: number;
  passingMarks: number;
  weight: number;
}

/**
 * The one exam call the generated client cannot make: the paper's date is a calendar date (`DateOnly`), and the generated
 * client sends a `Date` as a full UTC time, which the API refuses. The date is sent as plain `yyyy-MM-dd`, as the attendance
 * register does. Every other exam call uses the generated client.
 */
@Injectable({ providedIn: 'root' })
export class ExamPaperApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL, { optional: true }) ?? '';

  /** Adds a paper to a term; the server creates its assessment and its draft mark sheet. Returns the paper's public id. */
  createPaper(request: CreateExamPaperRequest): Observable<string> {
    return this.http.post<string>(`${this.baseUrl}/api/ExamTerms/papers`, request);
  }
}
