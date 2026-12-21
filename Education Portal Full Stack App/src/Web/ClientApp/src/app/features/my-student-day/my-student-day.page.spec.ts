import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL } from '../../web-api-client';
import { MyStudentDayPage } from './my-student-day.page';

describe('MyStudentDayPage', () => {
  it('shows the lessons the student is enrolled in, from the student portal', async () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
    });
    const fixture = TestBed.createComponent(MyStudentDayPage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();

    http.expectOne((r) => r.url === '/api/StudentPortal/my-day').flush([
      { id: 'a', courseId: 'b', courseName: 'Physics 9A', day: 'Friday', start: '08:00:00', end: '08:45:00', room: 'Lab 2' },
    ]);
    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Physics 9A');
    });
    expect(element.textContent).toContain('08:00 – 08:45');
  });
});
