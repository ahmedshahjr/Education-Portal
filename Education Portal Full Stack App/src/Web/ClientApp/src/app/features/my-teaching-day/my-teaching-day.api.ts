import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';
import { API_BASE_URL, MarkSheetSummaryDto, TimetableSlotDto } from '../../web-api-client';

/**
 * The teacher's own day (EDP-18). The server derives the teacher from the signed-in account and returns only that teacher's
 * lessons; the date is sent as a plain `yyyy-MM-dd` (the generated client would send a time and a UTC shift).
 */
@Injectable({ providedIn: 'root' })
export class MyTeachingDayApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL, { optional: true }) ?? '';

  /** The lessons of the signed-in teacher on a day, earliest first. Without a date the server uses today. */
  listLessons(date: string | null): Observable<TimetableSlotDto[]> {
    let params = new HttpParams();
    if (date) params = params.set('date', date);
    return this.http
      .get<unknown[]>(`${this.baseUrl}/api/TeacherPortal/my-day`, { params })
      .pipe(map((rows) => rows.map((row) => TimetableSlotDto.fromJS(row))));
  }

  /** The mark sheets of the courses the signed-in teacher teaches (the Exams module), of one exam term when given. */
  listMarkSheets(examTermId: string | null): Observable<MarkSheetSummaryDto[]> {
    let params = new HttpParams();
    if (examTermId) params = params.set('examTermId', examTermId);
    return this.http
      .get<unknown[]>(`${this.baseUrl}/api/TeacherPortal/my-mark-sheets`, { params })
      .pipe(map((rows) => rows.map((row) => MarkSheetSummaryDto.fromJS(row))));
  }

  /** Whether each of the teacher's sections has its attendance register saved and locked for today (the Attendance module). */
  listRegisters(): Observable<MyDailyRegisterRow[]> {
    return this.http.get<MyDailyRegisterRow[]>(`${this.baseUrl}/api/TeacherPortal/my-registers`);
  }
}

/** A section's attendance state for the day, as the teacher's portal returns it. */
export interface MyDailyRegisterRow {
  readonly sectionId: string;
  readonly sectionName: string;
  readonly saved: boolean;
  readonly locked: boolean;
}
