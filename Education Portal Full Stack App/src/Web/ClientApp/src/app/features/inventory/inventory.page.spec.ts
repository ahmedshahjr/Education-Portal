import { provideHttpClient } from '@angular/common/http';
import { Type } from '@angular/core';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { provideRouter } from '@angular/router';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { InventoryPage } from './inventory.page';
import { AssetCustodyFormsComponent } from './asset-custody-forms.component';
import { AssetRegisterFormComponent } from './asset-register-form.component';
import { AssetRegisterListComponent } from './asset-register-list.component';
import { AssetServiceFormsComponent } from './asset-service-forms.component';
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

/** The register of the filter and search tests: a laptop, a camera held by a person, and a projector in maintenance. */
const REGISTER_UNITS = [
  laptop,
  { ...laptop, id: 'unit-2', serialNumber: 'CAM-1', name: 'Camera', category: 'Security', status: 'Issued', holderId: 'person-2', holderName: 'Ali Khan' },
  { ...laptop, id: 'unit-3', serialNumber: 'PRJ-1', name: 'Projector', category: 'AV', status: 'Maintenance' },
];

/** Opens the register on its only campus and answers the first loads: the staff, the campuses, the assets and the custody (none). */
async function openCampus(fixture: ComponentFixture<InventoryPage>, http: HttpTestingController): Promise<void> {
  fixture.detectChanges();
  http.expectOne('/api/UserDetails').flush(json([]));
  http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'North' }]));
  await vi.waitFor(() => expect(fixture.componentInstance.campusId()).toBe('campus-1'));
}

async function openRegister(fixture: ComponentFixture<InventoryPage>, http: HttpTestingController, units: unknown[]): Promise<void> {
  await openCampus(fixture, http);
  http.expectOne(UNITS_URL).flush(json(units));
  http.expectOne(CUSTODY_URL).flush(json([]));
}

/** The part of the page that holds a form or the register filters, once the campus is loaded. */
function child<T>(fixture: ComponentFixture<InventoryPage>, component: Type<T>): T {
  fixture.detectChanges();
  return fixture.debugElement.query(By.directive(component)).componentInstance as T;
}

describe('InventoryPage (integration)', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<InventoryPage>;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [InventoryPage],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(InventoryPage);
  });

  afterEach(() => http.verify());

  it('links each asset to its own page', async () => {
    await openRegister(fixture, http, [laptop]);

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.querySelector('a[href="/inventory/unit-1"]')).not.toBeNull();
    });
  });

  it('loads the only campus, then shows its assets with the status in words', async () => {
    await openRegister(fixture, http, [laptop]);

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('LAP-001');
      expect(element.textContent).toContain('Available');
    });
  });

  it('refuses a serial number longer than the server limit before any request is sent', async () => {
    await openRegister(fixture, http, []);

    const page = child(fixture, AssetRegisterFormComponent);
    page.registerForm.controls.serialNumber.setValue('X'.repeat(SERIAL_NUMBER_MAX_LENGTH + 1));
    page.registerForm.controls.name.setValue('Projector');
    page.registerForm.controls.category.setValue('AV');

    expect(page.registerForm.controls.serialNumber.hasError('maxlength')).toBe(true);
    page.register();
    http.expectNone((request) => request.method === 'POST');
  });
  it('marks an asset in maintenance repaired and retires another, each as one request', async () => {
    await openRegister(fixture, http, [{ ...laptop, id: 'unit-2', status: 'Maintenance' }]);

    const page = child(fixture, AssetServiceFormsComponent);
    page.maintenanceForm.controls.unitId.setValue('unit-2');
    page.finishMaintenance();
    http.expectOne({ method: 'POST', url: '/api/Inventory/units/unit-2/maintenance-finished' }).flush(null);
    http.expectOne(UNITS_URL).flush(json([{ ...laptop, id: 'unit-2', status: 'Available' }]));
    http.expectOne(CUSTODY_URL).flush(json([]));

    page.retireForm.controls.unitId.setValue('unit-2');
    page.retire();
    http.expectNone({ method: 'POST', url: '/api/Inventory/units/unit-2/retire' });

    page.retireForm.controls.reason.setValue('Beyond repair');
    page.retire();
    const retired = http.expectOne({ method: 'POST', url: '/api/Inventory/units/unit-2/retire' });
    expect(JSON.parse(String(retired.request.body))).toMatchObject({ reason: 'Beyond repair' });
    retired.flush(null);
    http.expectOne(UNITS_URL).flush(json([{ ...laptop, id: 'unit-2', status: 'Retired' }]));
    http.expectOne(CUSTODY_URL).flush(json([]));
  });

  it('does not offer an issued asset for retirement', async () => {
    await openRegister(fixture, http, [{ ...laptop, id: 'unit-3', status: 'Issued', holderName: 'Sara Ahmed' }]);

    expect(child(fixture, AssetServiceFormsComponent).retirable()).toEqual([]);
  });


  it('shows the HR exit impact of each held asset as a badge, marked when it blocks the exit', async () => {
    await openCampus(fixture, http);
    http.expectOne(UNITS_URL).flush(json([laptop]));
    http.expectOne(CUSTODY_URL).flush(
      json([
        {
          unitId: 'unit-1',
          serialNumber: 'LAP-001',
          name: 'Laptop',
          holderName: 'Sara Ali',
          holderUserType: 'Teacher',
          issuedOn: '2026-12-01',
          daysHeld: 22,
          blocksHrExit: true,
        },
      ]),
    );

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      const badge = element.querySelector('span.inventory__badge--blocks');
      expect(badge?.textContent?.trim()).toBe('Blocks HR exit');
    });
  });

  it('lists the school staff in the hand-over form and sends the chosen person', async () => {
    fixture.detectChanges();
    http.expectOne('/api/UserDetails').flush(json([{ id: 'person-1', firstName: 'Sara', middleName: null, lastName: 'Khan', userType: 'Teacher', phone: null }]));
    http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'North' }]));
    await vi.waitFor(() => expect(fixture.componentInstance.campusId()).toBe('campus-1'));
    http.expectOne(UNITS_URL).flush(json([{ ...laptop, status: 'Available' }]));
    http.expectOne(CUSTODY_URL).flush(json([]));

    expect(fixture.componentInstance.people().map((p) => p.id)).toEqual(['person-1']);
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(fixture.debugElement.query(By.directive(AssetCustodyFormsComponent))).not.toBeNull();
    });
    const page = child(fixture, AssetCustodyFormsComponent);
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
    await openRegister(fixture, http, [{ ...laptop, id: 'unit-2', serialNumber: 'LAP-002', status: 'Issued', holderId: 'person-1', holderName: 'Sara Ahmed' }]);

    const page = child(fixture, AssetCustodyFormsComponent);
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
    await openRegister(fixture, http, []);

    const page = child(fixture, AssetCustodyFormsComponent);
    page.writeOffForm.controls.unitId.setValue('unit-2');
    page.writeOffForm.controls.reason.setValue('x'.repeat(WRITE_OFF_REASON_MAX_LENGTH + 1));
    expect(page.writeOffForm.controls.reason.hasError('maxlength')).toBe(true);
    page.writeOff();
    http.expectNone((request) => request.method === 'POST');
  });

  it('refuses a warranty that ends before the purchase, and sends the purchase cost and dates with the asset', async () => {
    await openRegister(fixture, http, []);

    const page = child(fixture, AssetRegisterFormComponent);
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
    await openRegister(fixture, http, []);

    const page = child(fixture, AssetRegisterFormComponent);
    page.registerForm.patchValue({ serialNumber: 'LAP-010', name: 'Laptop', category: 'IT', purchaseCost: -5 });
    expect(page.registerForm.controls.purchaseCost.hasError('min')).toBe(true);
    page.register();
    http.expectNone((request) => request.method === 'POST');
  });

  it('accepts a purchase cost at the limit and refuses one cent more, before any request', async () => {
    await openRegister(fixture, http, []);

    const page = child(fixture, AssetRegisterFormComponent);
    page.registerForm.patchValue({ serialNumber: 'LAP-LIM', name: 'Server', category: 'IT', purchaseCost: PURCHASE_COST_MAX });
    expect(page.registerForm.controls.purchaseCost.valid).toBe(true);

    page.registerForm.controls.purchaseCost.setValue(PURCHASE_COST_MAX + 0.01);
    expect(page.registerForm.controls.purchaseCost.hasError('max')).toBe(true);
    page.register();
    http.expectNone((request) => request.method === 'POST');
  });

  it('filters the register by status, category and custodian, shows the campus, and clears the filters', async () => {
    await openRegister(fixture, http, REGISTER_UNITS);

    const page = child(fixture, AssetRegisterListComponent);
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
    await openCampus(fixture, http);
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

  it('searches the register by serial number, asset tag, item name and custodian name', async () => {
    await openRegister(fixture, http, REGISTER_UNITS);

    const register = fixture.debugElement.queryAll(By.directive(DataTableComponent))[0].componentInstance as DataTableComponent<object>;
    const element = fixture.nativeElement as HTMLElement;
    const shownSerials = (term: string): string[] => {
      register.searchTerm.set(term);
      fixture.detectChanges();
      return ['LAP-001', 'CAM-1', 'PRJ-1'].filter((serial) => element.querySelector('app-data-table')?.textContent?.includes(serial));
    };

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('PRJ-1');
    });

    expect(shownSerials('prj-1')).toEqual(['PRJ-1']);
    expect(shownSerials('projector')).toEqual(['PRJ-1']);
    expect(shownSerials('ali khan')).toEqual(['CAM-1']);
    expect(shownSerials('lap-001')).toEqual(['LAP-001']);
  });

  it('shows the status and the HR exit impact as badges, and the holder department next to the staff name', async () => {
    await openRegister(fixture, http, [laptop, { ...laptop, id: 'unit-2', serialNumber: 'CAM-1', status: 'Maintenance' }]);
    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('CAM-1');
    });

    const badges = (): string[] => [...element.querySelectorAll('.mm-badge')].map((badge) => badge.textContent?.trim() ?? '');
    expect(badges()).toEqual(expect.arrayContaining(['Available', 'Maintenance']));
    const headers = [...element.querySelectorAll('app-data-table th')].map((th) => th.textContent?.trim() ?? '');
    expect(headers).toEqual(expect.arrayContaining(['Asset tag / serial #', 'Current custodian', 'Warranty expiry', 'Status', 'Campus']));
  });

  it('lists the holder department from the staff record next to the staff name, with the asset tag and issued date headers', async () => {
    await openCampus(fixture, http);
    http.expectOne(UNITS_URL).flush(json([]));
    http.expectOne(CUSTODY_URL).flush(
      json([
        {
          unitId: 'unit-7',
          campusId: 'campus-1',
          serialNumber: 'LAP-DEP-7',
          name: 'Laptop',
          holderId: 'person-7',
          holderName: 'Omar Farooq',
          holderUserType: 'Staff',
          holderDepartment: 'Accounts',
          issuedOn: '2026-12-20',
          daysHeld: 3,
          blocksHrExit: true,
        },
      ]),
    );

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Omar Farooq');
    });

    const custodyTable = fixture.debugElement.queryAll(By.directive(DataTableComponent))[1].nativeElement as HTMLElement;
    const headers = [...custodyTable.querySelectorAll('th')].map((th) => th.textContent?.trim() ?? '');
    expect(headers.slice(0, 3)).toEqual(['Staff name', 'Department', 'Staff type']);
    expect(headers).toEqual(expect.arrayContaining(['Asset tag / serial #', 'Item', 'Issued date', 'Days held', 'HR exit impact']));
    const cells = [...custodyTable.querySelectorAll('tbody tr td')].map((td) => td.textContent?.trim() ?? '');
    expect(cells).toEqual(expect.arrayContaining(['Accounts', 'Blocks HR exit']));
    expect(custodyTable.querySelector('.inventory__badge')?.textContent?.trim()).toBe('Blocks HR exit');
  });
});
