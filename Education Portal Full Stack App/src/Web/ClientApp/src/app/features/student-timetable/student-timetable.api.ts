import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';
import { API_BASE_URL, TimetableSlotDto } from '../../web-api-client';

/**
 * The student's lessons for one day (EDP-64), used by the weekly view. The date is sent as a plain `yyyy-MM-dd`: the generated
 * client would send a time and a UTC shift, so a day could move. The server still answers only the student's own classes.
 */
@Injectable({ providedIn: 'root' })
export class StudentTimetableApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL, { optional: true }) ?? '';

  /** The student's lessons on a day, earliest first. */
  listLessons(date: string): Observable<TimetableSlotDto[]> {
    const params = new HttpParams().set('date', date);
    return this.http
      .get<unknown[]>(`${this.baseUrl}/api/StudentPortal/my-day`, { params })
      .pipe(map((rows) => rows.map((row) => TimetableSlotDto.fromJS(row))));
  }
}
