import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { InventoryPage } from './inventory.page';
import { PURCHASE_COST_MAX, SERIAL_NUMBER_MAX_LENGTH, WRITE_OFF_REASON_MAX_LENGTH } from './inventory.logic';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });
const UNITS_URL = '/api/Inventory/units?campusId=campus-1';

const laptop = {
  id: 'unit-1',
  campusId: 'campus-1',
  serialNumber: 'LAP-001',
  name: 'Laptop',
  category: 'IT',
  status: 'Available',
  holderId: null,
  holderName: null,
};

describe('InventoryPage (integration)', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<InventoryPage>;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [InventoryPage],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(InventoryPage);
  });

  afterEach(() => http.verify());

  it('loads the only campus, then shows its assets with the status in words', async () => {
    fixture.detectChanges();
    http.expectOne('/api/UserDetails').flush(json([]));
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'North' }]));
    await vi.waitFor(() => expect(fixture.componentInstance.campusId()).toBe('campus-1'));
    http.expectOne(UNITS_URL).flush(json([laptop]));

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('LAP-001');
      expect(element.textContent).toContain('Available');
    });
  });

  it('refuses a serial number longer than the server limit before any request is sent', async () => {
    fixture.detectChanges();
    http.expectOne('/api/UserDetails').flush(json([]));
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'North' }]));
    await vi.waitFor(() => expect(fixture.componentInstance.campusId()).toBe('campus-1'));
    http.expectOne(UNITS_URL).flush(json([]));

    const page = fixture.componentInstance;
    page.registerForm.controls.serialNumber.setValue('X'.repeat(SERIAL_NUMBER_MAX_LENGTH + 1));
    page.registerForm.controls.name.setValue('Projector');
    page.registerForm.controls.category.setValue('AV');

    expect(page.registerForm.controls.serialNumber.hasError('maxlength')).toBe(true);
    page.register();
    http.expectNone((request) => request.method === 'POST');
  });
  it('marks an asset in maintenance repaired and retires another, each as one request', async () => {
    fixture.detectChanges();
    http.expectOne('/api/UserDetails').flush(json([]));
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'North' }]));
    await vi.waitFor(() => expect(fixture.componentInstance.campusId()).toBe('campus-1'));
    http.expectOne(UNITS_URL).flush(json([{ ...laptop, id: 'unit-2', status: 'Maintenance' }]));

    const page = fixture.componentInstance;
    page.maintenanceForm.controls.unitId.setValue('unit-2');
    page.finishMaintenance();
    http.expectOne({ method: 'POST', url: '/api/Inventory/units/unit-2/maintenance-finished' }).flush(null);
    http.expectOne(UNITS_URL).flush(json([{ ...laptop, id: 'unit-2', status: 'Available' }]));

    page.retireForm.controls.unitId.setValue('unit-2');
    page.retire();
    http.expectOne({ method: 'POST', url: '/api/Inventory/units/unit-2/retire' }).flush(null);
    http.expectOne(UNITS_URL).flush(json([{ ...laptop, id: 'unit-2', status: 'Retired' }]));
  });

  it('does not offer an issued asset for retirement', async () => {
    fixture.detectChanges();
    http.expectOne('/api/UserDetails').flush(json([]));
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'North' }]));
    await vi.waitFor(() => expect(fixture.componentInstance.campusId()).toBe('campus-1'));
    http.expectOne(UNITS_URL).flush(json([{ ...laptop, id: 'unit-3', status: 'Issued', holderName: 'Sara Ahmed' }]));

    expect(fixture.componentInstance.retirable()).toEqual([]);
  });


  it('shows the custody history of the chosen asset, with the holder and the return', async () => {
    fixture.detectChanges();
    http.match((request) => request.url.startsWith('/api/UserDetails')).forEach((people) => people.flush(json([])));
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'North' }]));
    await vi.waitFor(() => expect(fixture.componentInstance.campusId()).toBe('campus-1'));
    http.expectOne(UNITS_URL).flush(json([laptop]));

    const page = fixture.componentInstance;
    page.showHistory('unit-1');
    http.expectOne('/api/Inventory/units/unit-1/custody').flush(
      json([
        { holderId: 'person-2', holderName: 'Ali Khan', issuedOn: '2026-12-10', issueCondition: 'Lens cap missing', returnedOn: undefined, returnCondition: undefined },
        { holderId: 'person-1', holderName: 'Sara Ahmed', issuedOn: '2026-12-01', issueCondition: 'Good', returnedOn: '2026-12-05', returnCondition: 'Returned as handed over' },
      ]),
    );

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(page.history()?.map((row) => row.holderName)).toEqual(['Ali Khan', 'Sara Ahmed']);
      expect(element.textContent).toContain('Still with the holder');
      expect(element.textContent).toContain('Returned as handed over');
    });
  });

  it('lists the school staff in the hand-over form and sends the chosen person', async () => {
    fixture.detectChanges();
    http.expectOne('/api/UserDetails').flush(json([{ id: 'person-1', firstName: 'Sara', middleName: null, lastName: 'Khan', userType: 'Teacher', phone: null }]));
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'North' }]));
    await vi.waitFor(() => expect(fixture.componentInstance.campusId()).toBe('campus-1'));
    http.expectOne(UNITS_URL).flush(json([{ ...laptop, status: 'Available' }]));

    const page = fixture.componentInstance;
    expect(page.people().map((p) => p.id)).toEqual(['person-1']);
    page.issueForm.controls.unitId.setValue('unit-1');
    page.issueForm.controls.holderId.setValue('person-1');
    page.issueForm.controls.issueCondition.setValue('Good');
    page.issue();
    const sent = http.expectOne((request) => request.method === 'POST' && request.url === '/api/Inventory/units/unit-1/custody');
    expect(JSON.parse(String(sent.request.body)).holderId).toBe('person-1');
    sent.flush(json({}));
    await vi.waitFor(() => expect(page.issueForm.controls.holderId.value).toBe(''));
    http.match(UNITS_URL).forEach((reload) => reload.flush(json([])));
  });

  it('refuses a write-off without a reason before any request, and sends the reason with the asset', async () => {
    fixture.detectChanges();
    http.expectOne('/api/UserDetails').flush(json([]));
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'North' }]));
    await vi.waitFor(() => expect(fixture.componentInstance.campusId()).toBe('campus-1'));
    http.expectOne(UNITS_URL).flush(json([{ ...laptop, id: 'unit-2', serialNumber: 'LAP-002', status: 'Issued', holderId: 'person-1', holderName: 'Sara Ahmed' }]));

    const page = fixture.componentInstance;
    page.writeOffForm.controls.unitId.setValue('unit-2');
    page.writeOffForm.controls.reason.setValue('   ');
    expect(page.writeOffForm.controls.reason.hasError('pattern')).toBe(true);
    page.writeOff();
    http.expectNone((request) => request.method === 'POST');

    page.writeOffForm.controls.reason.setValue('Lost on the bus');
    page.writeOff();
    const sent = http.expectOne((request) => request.method === 'POST' && request.url === '/api/Inventory/units/unit-2/write-off');
    expect(JSON.parse(String(sent.request.body)).reason).toBe('Lost on the bus');
    sent.flush(null);
    await vi.waitFor(() => http.expectOne(UNITS_URL).flush(json([])));
  });

  it('refuses a write-off reason longer than the server limit before any request', async () => {
    fixture.detectChanges();
    http.expectOne('/api/UserDetails').flush(json([]));
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'North' }]));
    await vi.waitFor(() => expect(fixture.componentInstance.campusId()).toBe('campus-1'));
    http.expectOne(UNITS_URL).flush(json([]));

    const page = fixture.componentInstance;
    page.writeOffForm.controls.unitId.setValue('unit-2');
    page.writeOffForm.controls.reason.setValue('x'.repeat(WRITE_OFF_REASON_MAX_LENGTH + 1));
    expect(page.writeOffForm.controls.reason.hasError('maxlength')).toBe(true);
    page.writeOff();
    http.expectNone((request) => request.method === 'POST');
  });

  it('refuses a warranty that ends before the purchase, and sends the purchase cost and dates with the asset', async () => {
    fixture.detectChanges();
    http.expectOne('/api/UserDetails').flush(json([]));
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'North' }]));
    await vi.waitFor(() => expect(fixture.componentInstance.campusId()).toBe('campus-1'));
    http.expectOne(UNITS_URL).flush(json([]));

    const page = fixture.componentInstance;
    page.registerForm.setValue({
      serialNumber: 'LAP-009',
      name: 'Laptop',
      category: 'IT',
      purchaseCost: 900,
      purchasedOn: new Date(2026, 2, 1),
      warrantyExpiresOn: new Date(2026, 1, 28),
    });
    expect(page.registerForm.controls.warrantyExpiresOn.hasError('warrantyBeforePurchase')).toBe(true);
    page.register();
    http.expectNone((request) => request.method === 'POST');

    page.registerForm.controls.warrantyExpiresOn.setValue(new Date(2029, 2, 1));
    page.register();
    const sent = http.expectOne((request) => request.method === 'POST' && request.url === '/api/Inventory/units');
    const body = JSON.parse(String(sent.request.body));
    expect(body.purchaseCost).toBe(900);
    expect(body.purchasedOn).toBe('2026-03-01');
    expect(body.warrantyExpiresOn).toBe('2029-03-01');
    sent.flush(json('00000000-0000-0000-0000-000000000001'));
    await vi.waitFor(() => http.expectOne(UNITS_URL).flush(json([])));
  });

  it('refuses a negative purchase cost before any request', async () => {
    fixture.detectChanges();
    http.expectOne('/api/UserDetails').flush(json([]));
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'North' }]));
    await vi.waitFor(() => expect(fixture.componentInstance.campusId()).toBe('campus-1'));
    http.expectOne(UNITS_URL).flush(json([]));

    const page = fixture.componentInstance;
    page.registerForm.patchValue({ serialNumber: 'LAP-010', name: 'Laptop', category: 'IT', purchaseCost: -5 });
    expect(page.registerForm.controls.purchaseCost.hasError('min')).toBe(true);
    page.register();
    http.expectNone((request) => request.method === 'POST');
  });

  it('accepts a purchase cost at the limit and refuses one cent more, before any request', async () => {
    fixture.detectChanges();
    http.expectOne('/api/UserDetails').flush(json([]));
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'North' }]));
    await vi.waitFor(() => expect(fixture.componentInstance.campusId()).toBe('campus-1'));
    http.expectOne(UNITS_URL).flush(json([]));

    const page = fixture.componentInstance;
    page.registerForm.patchValue({ serialNumber: 'LAP-LIM', name: 'Server', category: 'IT', purchaseCost: PURCHASE_COST_MAX });
    expect(page.registerForm.controls.purchaseCost.valid).toBe(true);

    page.registerForm.controls.purchaseCost.setValue(PURCHASE_COST_MAX + 0.01);
    expect(page.registerForm.controls.purchaseCost.hasError('max')).toBe(true);
    page.register();
    http.expectNone((request) => request.method === 'POST');
  });
});
