import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';
import { API_BASE_URL, TimetableSlotDto } from '../../web-api-client';

/**
 * The student's own day (EDP-18). The server derives the student from the signed-in account and returns only the classes that student is enrolled in
 * lessons; the date is sent as a plain `yyyy-MM-dd` (the generated client would send a time and a UTC shift).
 */
@Injectable({ providedIn: 'root' })
export class MyStudentDayApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL, { optional: true }) ?? '';

  /** The lessons of the signed-in student on a day, earliest first. Without a date the server uses today. */
  listLessons(date: string | null): Observable<TimetableSlotDto[]> {
    let params = new HttpParams();
    if (date) params = params.set('date', date);
    return this.http
      .get<unknown[]>(`${this.baseUrl}/api/StudentPortal/my-day`, { params })
      .pipe(map((rows) => rows.map((row) => TimetableSlotDto.fromJS(row))));
  }
}
