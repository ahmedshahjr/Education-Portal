import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';
import { API_BASE_URL, AttendanceCorrectionDto, AttendanceLockChangeDto, AttendanceRegisterSummaryDto, AttendanceStatus, DailyRegisterDto, UnmarkedSectionDto } from '../../web-api-client';

/** One student's mark, as the save sends it. */
export interface AttendanceMarkRequest {
  studentId: string;
  status: AttendanceStatus;
  remarks?: string;
}

/**
 * The daily register API (EDP-33). The generated client sends `DateOnly` values as `toISOString()` (a time and a UTC shift),
 * which the API refuses, so the dates here are sent as plain `yyyy-MM-dd` (as the school calendar does). The answers are read
 * with the generated DTOs.
 */
@Injectable({ providedIn: 'root' })
export class AttendanceRegisterApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL, { optional: true }) ?? '';

  /** The roll of a section for a day, with the saved statuses (Present when not saved yet). */
  openRegister(sectionId: string, date: string): Observable<DailyRegisterDto> {
    const params = new HttpParams().set('sectionId', sectionId).set('date', date);
    return this.http
      .get<unknown>(`${this.baseUrl}/api/AttendanceRegisters/daily`, { params })
      .pipe(map((body) => DailyRegisterDto.fromJS(body)));
  }

  /** Saves the statuses of the whole roll of a section for a day. A change of a saved mark carries its reason (EDP-34). */
  saveRegister(sectionId: string, date: string, marks: readonly AttendanceMarkRequest[], correctionReason?: string): Observable<string> {
    return this.http.put<string>(`${this.baseUrl}/api/AttendanceRegisters/daily`, { sectionId, date, marks, correctionReason });
  }

  /** Locks or unlocks a saved register so teachers cannot change it (EDP-34). An unlock carries its reason. Needs the Approve right. */
  setRegisterLock(registerId: string, locked: boolean, reason?: string): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/api/AttendanceRegisters/lock`, { registerId, locked, reason }).pipe(map(() => undefined));
  }

  /** The lock and unlock history of a section, newest first, with the unlock reasons (EDP-34). */
  listLockHistory(sectionId: string | null): Observable<AttendanceLockChangeDto[]> {
    let params = new HttpParams();
    if (sectionId) params = params.set('sectionId', sectionId);
    return this.http
      .get<unknown[]>(`${this.baseUrl}/api/AttendanceRegisters/lock-history`, { params })
      .pipe(map((rows) => rows.map((row) => AttendanceLockChangeDto.fromJS(row))));
  }

  /** The correction audit log of a section in a date range, newest first (EDP-34). */
  listCorrections(
    sectionId: string | null,
    from: string | null = null,
    to: string | null = null,
    campusId: string | null = null,
    changedById: string | null = null,
    studentId: string | null = null,
  ): Observable<AttendanceCorrectionDto[]> {
    let params = new HttpParams();
    if (sectionId) params = params.set('sectionId', sectionId);
    if (campusId) params = params.set('campusId', campusId);
    if (changedById) params = params.set('changedById', changedById);
    if (studentId) params = params.set('studentId', studentId);
    if (from) params = params.set('from', from);
    if (to) params = params.set('to', to);
    return this.http
      .get<unknown[]>(`${this.baseUrl}/api/AttendanceRegisters/corrections`, { params })
      .pipe(map((rows) => rows.map((row) => AttendanceCorrectionDto.fromJS(row))));
  }

  /** The saved registers of a section in a date range, newest first. */
  listRegisters(sectionId: string | null, from: string | null, to: string | null, locked: boolean | null = null): Observable<AttendanceRegisterSummaryDto[]> {
    let params = new HttpParams();
    if (sectionId) params = params.set('sectionId', sectionId);
    if (from) params = params.set('from', from);
    if (to) params = params.set('to', to);
    if (locked !== null) params = params.set('locked', String(locked));
    return this.http
      .get<unknown[]>(`${this.baseUrl}/api/AttendanceRegisters`, { params })
      .pipe(map((rows) => rows.map((row) => AttendanceRegisterSummaryDto.fromJS(row))));
  }

  /** The sections with no saved register on the day (EDP-33 "Not yet marked"). */
  listUnmarked(date: string): Observable<UnmarkedSectionDto[]> {
    const params = new HttpParams().set('date', date);
    return this.http
      .get<unknown[]>(`${this.baseUrl}/api/AttendanceRegisters/unmarked`, { params })
      .pipe(map((rows) => rows.map((row) => UnmarkedSectionDto.fromJS(row))));
  }
}
