import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it } from 'vitest';
import { API_BASE_URL } from '../../web-api-client';
import { MyStudentDayApi } from './my-student-day.api';

describe('MyStudentDayApi', () => {
  it('reads the signed-in student day from the student portal, with the date as yyyy-MM-dd', () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
    });
    const api = TestBed.inject(MyStudentDayApi);
    const http = TestBed.inject(HttpTestingController);

    let lessons: unknown[] = [];
    api.listLessons('2026-12-21').subscribe((rows) => (lessons = rows));

    const request = http.expectOne((r) => r.url === '/api/StudentPortal/my-day');
    expect(request.request.params.get('date')).toBe('2026-12-21');
    request.flush([{ id: 'a', courseId: 'b', courseName: 'Physics', day: 'Monday', start: '08:00:00', end: '08:45:00' }]);
    expect(lessons).toHaveLength(1);
  });
});
