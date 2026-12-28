import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL } from '../../web-api-client';
import { HostelOutPassData, HostelOutPassDialog } from './hostel-out-pass.dialog';

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const CAMPUS = '0190f3a0-0000-7000-8000-000000000003';
const STUDENT = '0190f3a0-0000-7000-8000-000000000020';
const COLLECTING = '0190f3a0-0000-7000-8000-000000000021';
const NOT_COLLECTING = '0190f3a0-0000-7000-8000-000000000022';

const data: HostelOutPassData = { campusId: CAMPUS, students: [{ id: STUDENT, name: 'Ali Khan' }] };

const guardian = (guardianId: string, name: string, canCollectStudent: boolean) => ({
  guardianId,
  name,
  phone: null,
  hasLegalCustody: true,
  canCollectStudent,
  receivesAcademicNotices: true,
  receivesFinancialNotices: false,
});

function render() {
  const close = vi.fn();
  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      { provide: API_BASE_URL, useValue: '' },
      { provide: MAT_DIALOG_DATA, useValue: data },
      { provide: MatDialogRef, useValue: { close } },
    ],
  });
  const fixture = TestBed.createComponent(HostelOutPassDialog);
  const http = TestBed.inject(HttpTestingController);
  fixture.detectChanges();
  return { fixture, http, close };
}

describe('HostelOutPassDialog', () => {
  it('offers only the guardians who may collect the boarder', async () => {
    const { fixture, http } = render();

    fixture.componentInstance.onStudentPicked(STUDENT);
    http
      .expectOne(`/api/Students/${STUDENT}`)
      .flush(blob({ id: STUDENT, firstName: 'Ali', lastName: 'Khan', guardians: [guardian(COLLECTING, 'Sara Khan', true), guardian(NOT_COLLECTING, 'Omar Khan', false)] }));

    await vi.waitFor(() => {
      const names = fixture.componentInstance['guardians']().map((g) => g.name);
      expect(names).toEqual(['Sara Khan']);
    });
  });

  it('refuses a return that is not after the time the boarder leaves, before any request', () => {
    const { fixture, http } = render();
    const form = fixture.componentInstance['form'];
    form.patchValue({
      studentId: STUDENT,
      guardianId: COLLECTING,
      reason: 'Doctor visit',
      outAt: '2026-12-26T18:00',
      expectedReturnAt: '2026-12-26T09:00',
    });

    fixture.componentInstance.save();

    expect(fixture.componentInstance.returnOrderWrong).toBe(true);
    http.expectNone((r) => r.method === 'POST');
  });

  it('sends the request with the trimmed reason and the guardian who may collect', async () => {
    const { fixture, http, close } = render();
    fixture.componentInstance.onStudentPicked(STUDENT);
    http.expectOne(`/api/Students/${STUDENT}`).flush(blob({ id: STUDENT, firstName: 'Ali', lastName: 'Khan', guardians: [guardian(COLLECTING, 'Sara Khan', true)] }));
    await vi.waitFor(() => expect(fixture.componentInstance['guardians']()).toHaveLength(1));
    fixture.componentInstance['form'].patchValue({
      studentId: STUDENT,
      guardianId: COLLECTING,
      reason: '  Family wedding  ',
      outAt: '2026-12-26T08:00',
      expectedReturnAt: '2026-12-26T18:00',
    });

    fixture.componentInstance.save();

    const post = http.expectOne((r) => r.method === 'POST' && r.url === '/api/Hostel/outpasses');
    const body = JSON.parse(post.request.body as string);
    expect(body.campusId).toBe(CAMPUS);
    expect(body.studentId).toBe(STUDENT);
    expect(body.guardianId).toBe(COLLECTING);
    expect(body.reason).toBe('Family wedding');
    post.flush(blob('0190f3a0-0000-7000-8000-000000000040'));
    await vi.waitFor(() => expect(close).toHaveBeenCalledWith(true));
  });
});
