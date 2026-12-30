import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';
import { API_BASE_URL, DashboardKpisDto } from '../../../web-api-client';
import { dateKey } from '../../academic-calendar/academic-calendar.logic';

/** A card set the user can pick. The server shows only the cards of that set, and never more than the user's rights allow. */
export type DashboardViewName = 'All' | 'Principal' | 'Accountant' | 'HrManager' | 'AcademicCoordinator' | 'Admissions';

/**
 * Reads the dashboard KPI cards with the period as `yyyy-MM-dd` query values. The generated client sends a date as an ISO
 * timestamp in a query string, which the server does not read as a calendar date, so this service builds the query itself
 * (the same way as the substitute lists).
 */
@Injectable({ providedIn: 'root' })
export class DashboardKpisApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL, { optional: true }) ?? '';

  kpis(campusId: string | null, from: Date | null, to: Date | null, view: DashboardViewName): Observable<DashboardKpisDto> {
    let params = new HttpParams().set('view', view);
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

  /** Writes an export of the cards on screen to the security audit log (SEC-LOG-03). Call it before writing the file. */
  recordExport(format: 'Csv' | 'Pdf', campusId: string | null, from: Date | null, to: Date | null, view: DashboardViewName): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/api/Dashboard/exports`, {
      format,
      campusId,
      fromDate: from ? dateKey(from) : null,
      toDate: to ? dateKey(to) : null,
      view,
    });
  }
}
