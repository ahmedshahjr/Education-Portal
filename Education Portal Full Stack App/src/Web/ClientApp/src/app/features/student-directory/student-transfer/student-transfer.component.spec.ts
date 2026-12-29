import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { signal } from '@angular/core';
import { describe, expect, it, vi } from 'vitest';
import { CampusScopeService } from '../../../core/campus/campus-scope.service';
import { RightsService } from '../../../core/rights/rights.service';
import { ToastService } from '../../../shared/services/toast.service';
import { API_BASE_URL, AccessRight, ClassLevel, EnrolmentStatus } from '../../../web-api-client';
import { StudentTransferComponent } from './student-transfer.component';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const active = {
  enrolmentId: 'enr-1',
  classOfferingId: 'co-1',
  campusId: 'campus-1',
  level: ClassLevel.Class1,
  academicYear: '2026-27',
  status: EnrolmentStatus.Active,
  previousLevel: undefined,
  previousAcademicYear: undefined,
};

const offerings = [
  { id: 'co-1', campusId: 'campus-1', level: ClassLevel.Class1, academicYear: '2026-27', seatsAvailable: 5 },
  { id: 'co-2', campusId: 'campus-1', level: ClassLevel.Class2, academicYear: '2026-27', seatsAvailable: 5 },
  { id: 'co-3', campusId: 'campus-2', level: ClassLevel.Class3, academicYear: '2026-27', seatsAvailable: 5 },
  // Never offered: a full class, and a class of another year.
  { id: 'co-4', campusId: 'campus-1', level: ClassLevel.Class4, academicYear: '2026-27', seatsAvailable: 0 },
  { id: 'co-5', campusId: 'campus-1', level: ClassLevel.Class5, academicYear: '2027-28', seatsAvailable: 5 },
];

const campuses = [
  { id: 'campus-1', name: 'Main' },
  { id: 'campus-2', name: 'North' },
];

/** Gives the user the Academic setup Edit right on the campuses listed; with no list, on none. */
const setup = (enrolments: unknown[] = [active], editable: readonly string[] = ['campus-1', 'campus-2']) => {
  const toast = { success: vi.fn(), error: vi.fn() };
  const rights = { can: vi.fn((_module: unknown, right: AccessRight, campusId?: string) => right === AccessRight.Edit && (campusId === undefined ? editable.length > 0 : editable.includes(campusId))) };
  TestBed.configureTestingModule({
    imports: [StudentTransferComponent],
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      { provide: API_BASE_URL, useValue: '' },
      { provide: ToastService, useValue: toast },
      { provide: RightsService, useValue: rights },
      { provide: CampusScopeService, useValue: { campuses: signal(campuses) } },
    ],
  });
  const fixture = TestBed.createComponent(StudentTransferComponent);
  fixture.componentRef.setInput('studentEnrolments', enrolments);
  const http = TestBed.inject(HttpTestingController);
  http.expectOne((r) => r.url === '/api/ClassOfferings').flush(json(offerings));
  fixture.detectChanges();
  return { fixture, http, toast };
};

describe('StudentTransferComponent', () => {
  it('says there is nothing to transfer when no enrolment is in class', () => {
    const { fixture } = setup([{ ...active, status: EnrolmentStatus.Completed }]);

    expect(fixture.nativeElement.textContent).toContain('There is no active enrolment to transfer.');
  });

  it('hides the transfer action from a user without the Academic setup Edit right', () => {
    const { fixture } = setup([active], []);

    expect(fixture.nativeElement.querySelector('button')).toBeNull();
    expect(fixture.nativeElement.textContent).not.toContain('Transfer to another class');
  });

  it('offers the other classes on every campus the user may edit, and not the class the student is in', async () => {
    const { fixture } = setup();
    const component = fixture.componentInstance;
    // The generated client reads the offerings as a blob, so they arrive after a few ticks.
    await vi.waitFor(async () => {
      await fixture.whenStable();
      component['form'].controls.enrolmentId.setValue('enr-1');
      expect(component['targets']().map((o) => o.id)).toEqual(['co-2', 'co-3']);
    });
  });

  it('offers no class on a campus the user may not edit', async () => {
    const { fixture } = setup([active], ['campus-1']);
    const component = fixture.componentInstance;
    await vi.waitFor(async () => {
      await fixture.whenStable();
      component['form'].controls.enrolmentId.setValue('enr-1');
      expect(component['targets']().map((o) => o.id)).toEqual(['co-2']);
    });
  });

  it('sends the transfer to the server and reports success', async () => {
    const { fixture, http, toast } = setup();
    const component = fixture.componentInstance;
    const transferred = vi.fn();
    component.transferred.subscribe(transferred);
    component['form'].setValue({ enrolmentId: 'enr-1', classOfferingId: 'co-2' });

    component['transfer']();
    const request = http.expectOne((r) => r.url === '/api/Enrolments/transfers' && r.method === 'POST');
    expect(JSON.parse(request.request.body as string)).toEqual({ enrolmentId: 'enr-1', classOfferingId: 'co-2' });
    request.flush(json('enr-2'));

    await vi.waitFor(() => expect(toast.success).toHaveBeenCalled());
    expect(transferred).toHaveBeenCalledOnce();
  });

  it('shows the server refusal and keeps the form when the transfer is refused', async () => {
    const { fixture, http, toast } = setup();
    const component = fixture.componentInstance;
    component['form'].setValue({ enrolmentId: 'enr-1', classOfferingId: 'co-2' });

    component['transfer']();
    http
      .expectOne((r) => r.url === '/api/Enrolments/transfers')
      .flush(json({ title: 'No seat', detail: 'The class is full.', status: 400 }), { status: 400, statusText: 'Bad Request' });

    await vi.waitFor(() => expect(toast.error).toHaveBeenCalled());
    expect(component['form'].getRawValue().classOfferingId).toBe('co-2');
    http.verify();
  });

  it('does not send a transfer until both classes are chosen', () => {
    const { fixture, http } = setup();

    fixture.componentInstance['transfer']();

    http.expectNone((r) => r.url === '/api/Enrolments/transfers');
    expect(fixture.componentInstance['form'].touched).toBe(true);
  });
});
