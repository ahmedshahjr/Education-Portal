import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';
import { API_BASE_URL, DashboardKpisDto } from '../../../web-api-client';
import { dateKey } from '../../academic-calendar/academic-calendar.logic';

/**
 * Reads the dashboard KPI cards with the period as `yyyy-MM-dd` query values. The generated client sends a date as an ISO
 * timestamp in a query string, which the server does not read as a calendar date, so this service builds the query itself
 * (the same way as the substitute lists).
 */
@Injectable({ providedIn: 'root' })
export class DashboardKpisApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL, { optional: true }) ?? '';

  kpis(campusId: string | null, from: Date | null, to: Date | null): Observable<DashboardKpisDto> {
    let params = new HttpParams();
    if (campusId) {
      params = params.set('campusId', campusId);
    }
    if (from) {
      params = params.set('fromDate', dateKey(from));
    }
    if (to) {
      params = params.set('toDate', dateKey(to));
    }

    return this.http
      .get<unknown>(`${this.baseUrl}/api/Dashboard/kpis`, { params })
      .pipe(map((body) => DashboardKpisDto.fromJS(body)));
  }
}
