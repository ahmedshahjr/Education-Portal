import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { ToastService } from '../../../shared/services/toast.service';
import { API_BASE_URL, ClassLevel, EnrolmentStatus } from '../../../web-api-client';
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
  { id: 'co-1', campusId: 'campus-1', level: ClassLevel.Class1, academicYear: '2026-27' },
  { id: 'co-2', campusId: 'campus-1', level: ClassLevel.Class2, academicYear: '2026-27' },
  { id: 'co-3', campusId: 'campus-2', level: ClassLevel.Class3, academicYear: '2026-27' },
];

const setup = (enrolments: unknown[] = [active]) => {
  const toast = { success: vi.fn(), error: vi.fn() };
  TestBed.configureTestingModule({
    imports: [StudentTransferComponent],
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }, { provide: ToastService, useValue: toast }],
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

  it('offers only other classes on the campus of the chosen enrolment', async () => {
    const { fixture } = setup();
    const component = fixture.componentInstance;
    // The generated client reads the offerings as a blob, so they arrive after a few ticks.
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
