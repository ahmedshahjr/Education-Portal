import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { signal } from '@angular/core';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { CampusScopeService } from '../../../core/campus/campus-scope.service';
import { RightsService } from '../../../core/rights/rights.service';
import { closeDialogs } from '../../../shared/testing/confirm-question';
import { json, until } from '../../../shared/testing/http-test-helpers';
import { openedDialog, pickOption, renderDialog } from '../../../shared/testing/render-dialog';
import { API_BASE_URL, AccessRight, ClassLevel, EnrolmentStatus } from '../../../web-api-client';
import { StudentTransferComponent } from './student-transfer.component';
import { StudentTransferDialog } from './student-transfer.dialog';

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
const editRights = (editable: readonly string[]) => ({
  provide: RightsService,
  useValue: { can: (_module: unknown, right: AccessRight, campusId?: string) => right === AccessRight.Edit && (campusId === undefined ? editable.length > 0 : editable.includes(campusId)) },
});

const setup = (enrolments: unknown[] = [active], editable: readonly string[] = ['campus-1', 'campus-2']) => {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }, editRights(editable), { provide: CampusScopeService, useValue: { campuses: signal(campuses) } }],
  });
  const fixture = TestBed.createComponent(StudentTransferComponent);
  fixture.componentRef.setInput('studentEnrolments', enrolments);
  fixture.detectChanges();
  return { fixture, element: fixture.nativeElement as HTMLElement, http: TestBed.inject(HttpTestingController) };
};

afterEach(closeDialogs);

describe('StudentTransferComponent', () => {
  it('says there is nothing to transfer when no enrolment is in class', () => {
    const { element } = setup([{ ...active, status: EnrolmentStatus.Completed }]);

    expect(element.textContent).toContain('There is no active enrolment to transfer.');
    expect(element.querySelector('button')).toBeNull();
  });

  it('hides the transfer action from a user without the Academic setup Edit right', () => {
    const { element } = setup([active], []);

    expect(element.querySelector('button')).toBeNull();
    expect(element.textContent).not.toContain('Transfer to another class');
  });

  it('opens the dialog with the class the student is in, and tells the page after the transfer', async () => {
    const { fixture, element, http } = setup();
    const transferred = vi.fn();
    fixture.componentInstance.transferred.subscribe(transferred);

    element.querySelector('button')!.click();
    const dialog = await openedDialog('app-student-transfer-dialog');
    http.expectOne((r) => r.url === '/api/ClassOfferings').flush(json(offerings));
    await pickOption(dialog, 'classOfferingId', 'Class 2 · 2026-27 · Main');
    expect(transferred).not.toHaveBeenCalled();
    dialog.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
    http.expectOne({ method: 'POST', url: '/api/Enrolments/transfers' }).flush(json('enr-2'));

    await vi.waitFor(() => expect(transferred).toHaveBeenCalledOnce());
  });
});

describe('StudentTransferDialog', () => {
  const second = { ...active, enrolmentId: 'enr-9', classOfferingId: 'co-9' };
  const render = (editable: readonly string[] = ['campus-1', 'campus-2'], enrolments: unknown[] = [active]) => {
    const dialog = renderDialog(StudentTransferDialog, { enrolments }, [editRights(editable), { provide: CampusScopeService, useValue: { campuses: signal(campuses) } }]);
    dialog.http.expectOne((r) => r.url === '/api/ClassOfferings').flush(json(offerings));
    return dialog;
  };

  it('offers the other classes on every campus the user may edit, and not the class the student is in', async () => {
    const { fixture } = render();

    // The generated client reads the offerings as a blob, so they arrive after a few ticks.
    await until(fixture, () => expect(fixture.componentInstance['targets']().map((o) => o.id)).toEqual(['co-2', 'co-3']));
  });

  it('offers no class on a campus the user may not edit', async () => {
    const { fixture } = render(['campus-1']);

    await until(fixture, () => expect(fixture.componentInstance['targets']().map((o) => o.id)).toEqual(['co-2']));
  });

  it('sends the transfer to the server, then closes', async () => {
    const { fixture, http, close, submit } = render();
    fixture.componentInstance['form'].setValue({ enrolmentId: 'enr-1', classOfferingId: 'co-2' });

    submit();
    const request = http.expectOne({ method: 'POST', url: '/api/Enrolments/transfers' });
    expect(JSON.parse(request.request.body as string)).toEqual({ enrolmentId: 'enr-1', classOfferingId: 'co-2' });
    request.flush(json('enr-2'));

    await vi.waitFor(() => expect(close).toHaveBeenCalledWith(true));
  });

  it('shows the server refusal and keeps the form when the transfer is refused', async () => {
    const { fixture, element, http, close, submit } = render();
    fixture.componentInstance['form'].setValue({ enrolmentId: 'enr-1', classOfferingId: 'co-2' });

    submit();
    http
      .expectOne((r) => r.url === '/api/Enrolments/transfers')
      .flush(json({ errors: { classOfferingId: ['The class is full.'] } }), { status: 400, statusText: 'Bad Request' });

    await until(fixture, () => expect(element.textContent).toContain('The class is full.'));
    expect(fixture.componentInstance['form'].getRawValue().classOfferingId).toBe('co-2');
    expect(close).not.toHaveBeenCalled();
    http.verify();
  });

  it('does not send a transfer until both classes are chosen', () => {
    const { fixture, element, http, submit } = render(undefined, [active, second]);
    expect(fixture.componentInstance['form'].getRawValue()).toEqual({ enrolmentId: '', classOfferingId: '' });

    submit();

    expect(element.querySelectorAll('mat-error').length).toBe(2);
    http.expectNone((r) => r.url === '/api/Enrolments/transfers');
  });
});
