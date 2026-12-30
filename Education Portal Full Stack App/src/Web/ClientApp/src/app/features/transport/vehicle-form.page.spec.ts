import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { FormGroup } from '@angular/forms';
import { ActivatedRoute, convertToParamMap, provideRouter, Router } from '@angular/router';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { RightsService } from '../../core/rights/rights.service';
import { AccessRight, API_BASE_URL } from '../../web-api-client';
import { VehicleFormPage } from './vehicle-form.page';

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const CAMPUS = '0190f3a0-0000-7000-8000-000000000003';
const OTHER_CAMPUS = '0190f3a0-0000-7000-8000-000000000004';
const VEHICLE = '0190f3a0-0000-7000-8000-000000000030';
const DRIVER = '0190f3a0-0000-7000-8000-000000000060';
const CONDUCTOR = '0190f3a0-0000-7000-8000-000000000061';

const vehicle = {
  id: VEHICLE, campusId: CAMPUS, plateNumber: 'LEB-1234', seatCapacity: 40, seatsTaken: 12, fitnessExpiry: '2027-03-01', insuranceExpiry: '2027-06-30',
  driverStatus: 'Cleared', conductorStatus: 'NoDriver', driverId: DRIVER, driverName: 'Bilal Khan',
};
const staff = [{ id: 's1', personId: CONDUCTOR, firstName: 'Sana', lastName: 'Ali' }];

/** Opens the page to add a vehicle, or to edit one when `vehicles` is given. */
async function render(vehicles?: unknown[], rights: readonly AccessRight[] = [AccessRight.Edit, AccessRight.Delete]) {
  const snapshot = {
    paramMap: convertToParamMap(vehicles ? { vehicleId: VEHICLE } : {}),
    queryParamMap: convertToParamMap(vehicles ? {} : { campusId: CAMPUS }),
  };
  TestBed.configureTestingModule({
    providers: [
      provideRouter([]),
      provideHttpClient(),
      provideHttpClientTesting(),
      { provide: API_BASE_URL, useValue: '' },
      { provide: ActivatedRoute, useValue: { snapshot } },
      { provide: RightsService, useValue: { can: (_: unknown, right: AccessRight) => rights.includes(right) } },
    ],
  });
  const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
  const fixture = TestBed.createComponent(VehicleFormPage);
  const http = TestBed.inject(HttpTestingController);
  const element = fixture.nativeElement as HTMLElement;
  fixture.detectChanges();
  http.expectOne('/api/Campuses').flush(blob([{ id: CAMPUS, name: 'Main campus' }, { id: OTHER_CAMPUS, name: 'North campus' }]));
  if (vehicles) {
    http.expectOne((r) => r.url.startsWith('/api/Transport/vehicles')).flush(blob(vehicles));
  }
  const page = fixture.componentInstance;
  const form = page['form'] as FormGroup;
  const answerStaff = (campusId: string) =>
    vi.waitFor(() => http.expectOne((r) => r.url.startsWith('/api/StaffProfiles') && r.url.includes(campusId)).flush(blob(staff)));
  const submit = () => {
    element.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
    fixture.detectChanges();
  };
  return { fixture, http, element, page, form, navigate, answerStaff, submit };
}

const typed = { plateNumber: ' LEB-9 ', seatCapacity: 30, fitnessExpiry: new Date(2027, 2, 1), insuranceExpiry: new Date(2027, 5, 30) };

afterEach(() => document.querySelectorAll('.cdk-overlay-container').forEach((overlay) => overlay.remove()));

describe('VehicleFormPage: add', () => {
  it('adds the vehicle with its driver and conductor in one request and goes back to its campus', async () => {
    const { http, form, page, navigate, answerStaff, submit } = await render();
    await answerStaff(CAMPUS);
    form.patchValue({ ...typed, conductorId: CONDUCTOR });
    form.markAsDirty();

    submit();

    const post = http.expectOne((r) => r.method === 'POST' && r.url === '/api/Transport/vehicles');
    const body = JSON.parse(post.request.body as string);
    expect(body).toEqual({ campusId: CAMPUS, plateNumber: 'LEB-9', seatCapacity: 30, fitnessExpiry: '2027-03-01', insuranceExpiry: '2027-06-30', conductorId: CONDUCTOR });
    post.flush(blob(VEHICLE));
    await vi.waitFor(() => expect(navigate).toHaveBeenCalledWith(['/transport'], { queryParams: { campusId: CAMPUS } }));
    expect(page.hasUnsavedChanges()).toBe(false);
  });

  it.each([
    ['a blank plate number', { plateNumber: '   ' }, 'This field is required.'],
    ['a plate number over 20 characters', { plateNumber: 'X'.repeat(21) }, 'at most 20 characters'],
    ['no seats', { seatCapacity: 0 }, 'from 1 to 200'],
    ['more seats than the server allows', { seatCapacity: 201 }, 'from 1 to 200'],
    ['no expiry date', { fitnessExpiry: null }, 'This field is required.'],
  ])('sends nothing for %s and says why', async (_, wrong, message) => {
    const { http, form, element, submit } = await render();
    form.patchValue({ ...typed, ...wrong });

    submit();

    http.expectNone((r) => r.method === 'POST');
    expect(element.querySelector('mat-error')!.textContent).toContain(message);
    expect(element.querySelector('[role="status"]')!.textContent).toBe('Fields that need attention: 1');
  });

  it('empties the crew and reads the staff again when the campus changes', async () => {
    const { page, form, answerStaff } = await render();
    await answerStaff(CAMPUS);
    form.patchValue({ driverId: CONDUCTOR, campusId: OTHER_CAMPUS });

    page['campusChanged'](OTHER_CAMPUS);

    expect(form.value).toMatchObject({ driverId: '', conductorId: '' });
    await answerStaff(OTHER_CAMPUS);
    await vi.waitFor(() => expect(page['drivers']()).toHaveLength(1));
  });
});

describe('VehicleFormPage: edit', () => {
  const edit = async (rights?: readonly AccessRight[]) => {
    const rendered = await render([vehicle], rights);
    await rendered.answerStaff(CAMPUS);
    await vi.waitFor(() => {
      rendered.fixture.detectChanges();
      expect(rendered.page['conductors']()).toHaveLength(1);
    });
    return rendered;
  };

  it('opens with the saved values and keeps the campus and the crew the staff list does not have', async () => {
    const { form, page } = await edit();

    expect(form.getRawValue()).toMatchObject({ campusId: CAMPUS, plateNumber: 'LEB-1234', seatCapacity: 40, driverId: DRIVER, conductorId: '' });
    expect(form.controls['campusId'].disabled).toBe(true);
    expect(page['drivers']()[0]).toEqual({ id: DRIVER, name: 'Bilal Khan' });
    expect(page.hasUnsavedChanges()).toBe(false);
  });

  it('saves the vehicle, a removed driver and a new conductor in one request', async () => {
    const { http, form, submit } = await edit();
    form.patchValue({ driverId: '', conductorId: CONDUCTOR });

    submit();

    const put = http.expectOne((r) => r.method === 'PUT' && r.url === `/api/Transport/vehicles/${VEHICLE}`);
    const body = JSON.parse(put.request.body as string);
    expect(body).toMatchObject({ vehicleId: VEHICLE, plateNumber: 'LEB-1234', conductorId: CONDUCTOR });
    expect(body.driverId).toBeUndefined();
  });

  it('shows why the server refused the save and keeps what was typed', async () => {
    const { fixture, http, element, form, submit, navigate } = await edit();
    form.patchValue({ seatCapacity: 5 });
    submit();

    const refusal = { errors: { SeatCapacity: ['Students hold more seats than this.'] } };
    http.expectOne((r) => r.method === 'PUT').flush(blob(refusal), { status: 400, statusText: 'Bad Request' });

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.querySelector('[role="alert"]')!.textContent).toContain('Students hold more seats than this.');
    });
    expect(form.getRawValue().seatCapacity).toBe(5);
    expect(navigate).not.toHaveBeenCalled();
  });

  it('deletes only after the question, and offers it only with the Delete right', async () => {
    const { http, element } = await edit();
    const button = () => element.querySelector<HTMLButtonElement>('.mm-btn-danger-outline');
    button()!.click();
    await vi.waitFor(() => expect(document.querySelector('.mm-confirm__item')?.textContent).toBe('LEB-1234'));
    http.expectNone((r) => r.method === 'DELETE');
    document.querySelector<HTMLButtonElement>('mat-dialog-container .mm-btn-danger')!.click();
    await vi.waitFor(() => http.expectOne((r) => r.method === 'DELETE' && r.url === `/api/Transport/vehicles/${VEHICLE}`));

    TestBed.resetTestingModule();
    const editor = await edit([AccessRight.Edit]);
    expect(editor.element.querySelector('.mm-btn-danger-outline')).toBeNull();
  });

  it('says so and saves nothing when the vehicle is gone', async () => {
    const { fixture, http, element, submit } = await render([]);
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('This vehicle was not found.');
    });

    submit();

    http.expectNone((r) => r.method === 'PUT');
  });
});
