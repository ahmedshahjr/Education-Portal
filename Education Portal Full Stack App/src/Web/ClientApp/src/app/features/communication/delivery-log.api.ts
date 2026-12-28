import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';
import { API_BASE_URL, DeliveryLogDto, OutboxChannel, OutboxStatus } from '../../web-api-client';
import { dateKey } from '../academic-calendar/academic-calendar.logic';

/** The filters of the delivery log; an unset one is left out of the query. */
export interface DeliveryLogFilter {
  readonly status?: OutboxStatus;
  readonly channel?: OutboxChannel;
  readonly from: Date | null;
  readonly to: Date | null;
  readonly campusId?: string;
}

/**
 * Reads the delivery log (EDP-48). The generated client sends the `from` and `to` dates with `toISOString()`, which the
 * API's `DateOnly` parameters refuse; this sends them as plain `yyyy-MM-dd`.
 */
@Injectable({ providedIn: 'root' })
export class DeliveryLogApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL, { optional: true }) ?? '';

  read(filter: DeliveryLogFilter): Observable<DeliveryLogDto[]> {
    let params = new HttpParams();
    const values = {
      status: filter.status,
      channel: filter.channel,
      from: filter.from ? dateKey(filter.from) : undefined,
      to: filter.to ? dateKey(filter.to) : undefined,
      campusId: filter.campusId,
    };
    for (const [name, value] of Object.entries(values)) {
      if (value !== undefined) {
        params = params.set(name, value);
      }
    }
    return this.http
      .get<unknown[]>(`${this.baseUrl}/api/DeliveryLogs`, { params })
      .pipe(map((rows) => rows.map((row) => DeliveryLogDto.fromJS(row))));
  }
}
