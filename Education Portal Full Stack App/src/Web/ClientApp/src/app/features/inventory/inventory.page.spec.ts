import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { InventoryPage } from './inventory.page';
import { PURCHASE_COST_MAX, SERIAL_NUMBER_MAX_LENGTH, WRITE_OFF_REASON_MAX_LENGTH } from './inventory.logic';
import { InventoryStatus } from '../../web-api-client';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });
const UNITS_URL = '/api/Inventory/units?campusId=campus-1';
const CUSTODY_URL = '/api/Inventory/custody?campusId=campus-1';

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
    http.expectOne(CUSTODY_URL).flush(json([]));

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
    http.expectOne(CUSTODY_URL).flush(json([]));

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
    http.expectOne(CUSTODY_URL).flush(json([]));

    const page = fixture.componentInstance;
    page.maintenanceForm.controls.unitId.setValue('unit-2');
    page.finishMaintenance();
    http.expectOne({ method: 'POST', url: '/api/Inventory/units/unit-2/maintenance-finished' }).flush(null);
    http.expectOne(UNITS_URL).flush(json([{ ...laptop, id: 'unit-2', status: 'Available' }]));
    http.expectOne(CUSTODY_URL).flush(json([]));

    page.retireForm.controls.unitId.setValue('unit-2');
    page.retire();
    http.expectOne({ method: 'POST', url: '/api/Inventory/units/unit-2/retire' }).flush(null);
    http.expectOne(UNITS_URL).flush(json([{ ...laptop, id: 'unit-2', status: 'Retired' }]));
    http.expectOne(CUSTODY_URL).flush(json([]));
  });

  it('does not offer an issued asset for retirement', async () => {
    fixture.detectChanges();
    http.expectOne('/api/UserDetails').flush(json([]));
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'North' }]));
    await vi.waitFor(() => expect(fixture.componentInstance.campusId()).toBe('campus-1'));
    http.expectOne(UNITS_URL).flush(json([{ ...laptop, id: 'unit-3', status: 'Issued', holderName: 'Sara Ahmed' }]));
    http.expectOne(CUSTODY_URL).flush(json([]));

    expect(fixture.componentInstance.retirable()).toEqual([]);
  });


  it('shows the custody history of the chosen asset, with the holder and the return', async () => {
    fixture.detectChanges();
    http.match((request) => request.url.startsWith('/api/UserDetails')).forEach((people) => people.flush(json([])));
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'North' }]));
    await vi.waitFor(() => expect(fixture.componentInstance.campusId()).toBe('campus-1'));
    http.expectOne(UNITS_URL).flush(json([laptop]));
    http.expectOne(CUSTODY_URL).flush(json([]));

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
    http.expectOne(CUSTODY_URL).flush(json([]));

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
    http.match(CUSTODY_URL).forEach((custodyReload) => custodyReload.flush(json([])));
  });

  it('refuses a write-off without a reason before any request, and sends the reason with the asset', async () => {
    fixture.detectChanges();
    http.expectOne('/api/UserDetails').flush(json([]));
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'North' }]));
    await vi.waitFor(() => expect(fixture.componentInstance.campusId()).toBe('campus-1'));
    http.expectOne(UNITS_URL).flush(json([{ ...laptop, id: 'unit-2', serialNumber: 'LAP-002', status: 'Issued', holderId: 'person-1', holderName: 'Sara Ahmed' }]));
    http.expectOne(CUSTODY_URL).flush(json([]));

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
    await vi.waitFor(() => http.expectOne(CUSTODY_URL).flush(json([])));
  });

  it('refuses a write-off reason longer than the server limit before any request', async () => {
    fixture.detectChanges();
    http.expectOne('/api/UserDetails').flush(json([]));
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'North' }]));
    await vi.waitFor(() => expect(fixture.componentInstance.campusId()).toBe('campus-1'));
    http.expectOne(UNITS_URL).flush(json([]));
    http.expectOne(CUSTODY_URL).flush(json([]));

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
    http.expectOne(CUSTODY_URL).flush(json([]));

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
    await vi.waitFor(() => http.expectOne(CUSTODY_URL).flush(json([])));
  });

  it('refuses a negative purchase cost before any request', async () => {
    fixture.detectChanges();
    http.expectOne('/api/UserDetails').flush(json([]));
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'North' }]));
    await vi.waitFor(() => expect(fixture.componentInstance.campusId()).toBe('campus-1'));
    http.expectOne(UNITS_URL).flush(json([]));
    http.expectOne(CUSTODY_URL).flush(json([]));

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
    http.expectOne(CUSTODY_URL).flush(json([]));

    const page = fixture.componentInstance;
    page.registerForm.patchValue({ serialNumber: 'LAP-LIM', name: 'Server', category: 'IT', purchaseCost: PURCHASE_COST_MAX });
    expect(page.registerForm.controls.purchaseCost.valid).toBe(true);

    page.registerForm.controls.purchaseCost.setValue(PURCHASE_COST_MAX + 0.01);
    expect(page.registerForm.controls.purchaseCost.hasError('max')).toBe(true);
    page.register();
    http.expectNone((request) => request.method === 'POST');
  });

  it('filters the register by status, category and custodian, shows the campus, and clears the filters', async () => {
    fixture.detectChanges();
    http.expectOne('/api/UserDetails').flush(json([]));
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'North' }]));
    await vi.waitFor(() => expect(fixture.componentInstance.campusId()).toBe('campus-1'));
    http.expectOne(UNITS_URL).flush(
      json([
        laptop,
        { ...laptop, id: 'unit-2', serialNumber: 'CAM-1', name: 'Camera', category: 'Security', status: 'Issued', holderId: 'person-2', holderName: 'Ali Khan' },
        { ...laptop, id: 'unit-3', serialNumber: 'PRJ-1', name: 'Projector', category: 'AV', status: 'Maintenance' },
      ]),
    );
    http.expectOne(CUSTODY_URL).flush(json([]));

    const page = fixture.componentInstance;
    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('North');
      expect(element.textContent).toContain('PRJ-1');
    });

    page.statusFilter.set(InventoryStatus.Issued);
    fixture.detectChanges();
    expect(page.filteredUnits().map((u) => u.serialNumber)).toEqual(['CAM-1']);
    expect(element.textContent).toContain('CAM-1');
    expect(element.textContent).not.toContain('LAP-001');

    page.statusFilter.set(null);
    page.categoryFilter.set('AV');
    fixture.detectChanges();
    expect(page.filteredUnits().map((u) => u.serialNumber)).toEqual(['PRJ-1']);

    page.categoryFilter.set(null);
    page.holderFilter.set('person-2');
    fixture.detectChanges();
    expect(page.filteredUnits().map((u) => u.serialNumber)).toEqual(['CAM-1']);

    page.clearFilters();
    fixture.detectChanges();
    expect(page.filteredUnits().length).toBe(3);
    expect(page.custodians().map((c) => c.name)).toEqual(['Ali Khan']);
  });

  it('lists the assets staff hold now with the days held and whether they block the HR exit', async () => {
    fixture.detectChanges();
    http.expectOne('/api/UserDetails').flush(json([]));
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'North' }]));
    await vi.waitFor(() => expect(fixture.componentInstance.campusId()).toBe('campus-1'));
    http.expectOne(UNITS_URL).flush(json([]));
    http.expectOne(CUSTODY_URL).flush(
      json([
        {
          unitId: 'unit-2',
          campusId: 'campus-1',
          serialNumber: 'CAM-1',
          name: 'Camera',
          holderId: 'person-2',
          holderName: 'Ali Khan',
          holderUserType: 'Staff',
          issuedOn: '2026-12-10',
          daysHeld: 13,
          blocksHrExit: true,
        },
        {
          unitId: 'unit-1',
          campusId: 'campus-1',
          serialNumber: 'LAP-001',
          name: 'Laptop',
          holderId: 'person-1',
          holderName: 'Sara Ahmed',
          holderUserType: 'Teacher',
          issuedOn: '2026-12-20',
          daysHeld: 3,
          blocksHrExit: false,
        },
      ]),
    );

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Assets held now');
      expect(element.textContent).toContain('Ali Khan');
      expect(element.textContent).toContain('Staff');
      expect(element.textContent).toContain('13');
      expect(element.textContent).toContain('Blocks HR exit');
      expect(element.textContent).toContain('No open HR exit');
    });
  });

  it('shows the asset profile with cost and warranty, and does not show a missing cost as zero', async () => {
    fixture.detectChanges();
    http.expectOne('/api/UserDetails').flush(json([]));
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'North' }]));
    await vi.waitFor(() => expect(fixture.componentInstance.campusId()).toBe('campus-1'));
    http.expectOne(UNITS_URL).flush(
      json([
        { ...laptop, purchaseCost: 1200.5, purchasedOn: '2026-12-01', warrantyExpiresOn: '2027-12-01' },
        { ...laptop, id: 'unit-2', serialNumber: 'CAM-2', purchaseCost: null, purchasedOn: null, warrantyExpiresOn: null },
      ]),
    );
    http.expectOne(CUSTODY_URL).flush(json([]));

    const page = fixture.componentInstance;
    const element = fixture.nativeElement as HTMLElement;

    page.showHistory('unit-1');
    http.expectOne('/api/Inventory/units/unit-1/custody').flush(json([]));
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Asset profile');
      expect(element.textContent).toMatch(/1.?200\.50/);
    });

    // An asset with no recorded cost or dates shows "Not recorded", never a zero cost.
    page.showHistory('unit-2');
    http.expectOne('/api/Inventory/units/unit-2/custody').flush(json([]));
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Not recorded');
      expect(element.textContent).not.toContain('0.00');
    });
  });
});
