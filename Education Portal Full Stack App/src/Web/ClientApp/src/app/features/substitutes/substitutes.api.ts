import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';
import { API_BASE_URL, SubstitutionPeriodDto, SubstituteCandidateDto } from '../../web-api-client';
import { dateKey } from '../academic-calendar/academic-calendar.logic';

/**
 * Reads the substitute lists with calendar dates as `yyyy-MM-dd` query values. The generated client sends a date as an ISO
 * timestamp in a query string, which the server does not read as a date, so this service builds the query itself.
 */
@Injectable({ providedIn: 'root' })
export class SubstitutesApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL, { optional: true }) ?? '';

  periods(from: Date, to: Date, campusId: string | null, uncoveredOnly: boolean): Observable<SubstitutionPeriodDto[]> {
    let params = new HttpParams().set('from', dateKey(from)).set('to', dateKey(to)).set('uncoveredOnly', String(uncoveredOnly));
    if (campusId) {
      params = params.set('campusId', campusId);
    }

    return this.http
      .get<unknown[]>(`${this.baseUrl}/api/Substitutes/periods`, { params })
      .pipe(map((rows) => rows.map((row) => SubstitutionPeriodDto.fromJS(row))));
  }

  candidates(slotId: string, date: Date): Observable<SubstituteCandidateDto[]> {
    const params = new HttpParams().set('slotId', slotId).set('date', dateKey(date));
    return this.http
      .get<unknown[]>(`${this.baseUrl}/api/Substitutes/candidates`, { params })
      .pipe(map((rows) => rows.map((row) => SubstituteCandidateDto.fromJS(row))));
  }
}
