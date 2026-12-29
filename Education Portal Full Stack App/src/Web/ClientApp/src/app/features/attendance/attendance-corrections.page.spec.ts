import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap } from '@angular/router';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL } from '../../web-api-client';
import { AttendanceCorrectionsPage } from './attendance-corrections.page';

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });
const LOG = '/api/AttendanceRegisters/corrections';
const SECTION = '0190f3a0-0000-7000-8000-000000000001';
const CAMPUS = '0190f3a0-0000-7000-8000-000000000003';
const SARA = '0190f3a0-0000-7000-8000-000000000012';

const correction = {
  changedAt: '2026-12-24T08:00:00Z',
  campusId: CAMPUS,
  campusName: 'Main Campus',
  sectionId: SECTION,
  sectionName: 'Grade 5 - A',
  date: '2026-12-24',
  studentName: 'Ali Khan',
  oldStatus: 'Present',
  newStatus: 'Late',
  reason: 'Late bus',
  changedBy: 'Hina Khan',
};

interface Host {
  setCampus(id: string | null): void;
  setSection(id: string | null): void;
  setStudent(id: string | null): void;
  setChangedBy(id: string | null): void;
  setDate(end: 'from' | 'to', value: string): void;
  students(): readonly { id: string; name: string }[];
}

async function render() {
  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      { provide: API_BASE_URL, useValue: '' },
      { provide: ActivatedRoute, useValue: { snapshot: { queryParamMap: convertToParamMap({}) } } },
    ],
  });
  const http = TestBed.inject(HttpTestingController);
  const fixture = TestBed.createComponent(AttendanceCorrectionsPage);
  fixture.detectChanges();
  http.expectOne((r) => r.url === LOG).flush([correction]);
  http.expectOne((r) => r.url.startsWith('/api/Sections')).flush(blob([{ sectionId: SECTION, name: 'Grade 5 - A' }]));
  return { fixture, http, host: fixture.componentInstance as unknown as Host, element: fixture.nativeElement as HTMLElement };
}

describe('AttendanceCorrectionsPage', () => {
  it('lists each correction with its campus, section and reason', async () => {
    const { fixture, element } = await render();

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Late bus');
    });
    expect(element.textContent).toContain('Main Campus');
    expect(element.textContent).toContain('Grade 5 - A');
  });

  it('reloads with the chosen campus, person and dates', async () => {
    const { http, host } = await render();
    const next = () => http.expectOne((r) => r.url === LOG);

    host.setCampus(CAMPUS);
    expect(next().request.params.get('campusId')).toBe(CAMPUS);
    host.setChangedBy(SARA);
    expect(next().request.params.get('changedById')).toBe(SARA);
    host.setDate('from', '2026-12-01');
    const dated = next().request.params;
    expect(dated.get('from')).toBe('2026-12-01');
    expect(dated.has('to')).toBe(false);
  });

  it('offers the students of the chosen section and filters by one', async () => {
    const { http, host } = await render();

    host.setSection(SECTION);
    http.expectOne((r) => r.url === LOG && r.params.get('sectionId') === SECTION).flush([]);
    http
      .expectOne((r) => r.url === '/api/AttendanceRegisters/daily')
      .flush({ sectionId: SECTION, sectionName: 'Grade 5 - A', students: [{ studentId: SARA, name: 'Sara Khan', status: 'Present' }] });
    await vi.waitFor(() => expect(host.students()).toEqual([{ id: SARA, name: 'Sara Khan' }]));

    host.setStudent(SARA);
    expect(http.expectOne((r) => r.url === LOG).request.params.get('studentId')).toBe(SARA);
  });
});
