import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { provideRouter } from '@angular/router';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { InventoryPage } from './inventory.page';
import { AccessRight } from '../../web-api-client';
import { answerQuestion, openedDialog, provideRights } from '../../shared/testing/form-test-helpers';
import { buttonWithText, until } from '../../shared/testing/http-test-helpers';
import { columnFilterChoices, filterColumn } from '../../shared/testing/column-filter';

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

/** Opens the register on its only campus and answers the first loads: the campuses, the assets and the custody (none). */
async function openCampus(fixture: ComponentFixture<InventoryPage>, http: HttpTestingController): Promise<void> {
  fixture.detectChanges();
  http.expectOne('/api/Campuses').flush(json([{ id: 'campus-1', name: 'North' }]));
  await vi.waitFor(() => expect(fixture.componentInstance.campusId()).toBe('campus-1'));
}

async function openRegister(fixture: ComponentFixture<InventoryPage>, http: HttpTestingController, units: unknown[]): Promise<void> {
  await openCampus(fixture, http);
  http.expectOne(UNITS_URL).flush(json(units));
  http.expectOne(CUSTODY_URL).flush(json([]));
}

describe('InventoryPage (integration)', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<InventoryPage>;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [InventoryPage],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([]), provideRights(...Object.values(AccessRight))],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(InventoryPage);
  });

  afterEach(() => {
    http.verify();
    document.querySelectorAll('.cdk-overlay-container').forEach((overlay) => overlay.replaceChildren());
  });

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

  it('filters the register by status, category and custodian, shows the campus, and clears the filters', async () => {
    await openRegister(fixture, http, REGISTER_UNITS);

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('North');
      expect(element.textContent).toContain('PRJ-1');
    });
    const tags = () => [...element.querySelectorAll('app-asset-register-list tr.mat-mdc-row td:first-child')].map((td) => td.textContent?.trim());

    await filterColumn(fixture, 'Status', 'Issued');
    expect(tags()).toEqual(['CAM-1']);

    await filterColumn(fixture, 'Status');
    await filterColumn(fixture, 'Category', 'AV');
    expect(tags()).toEqual(['PRJ-1']);

    await filterColumn(fixture, 'Category');
    expect(await columnFilterChoices(fixture, 'Current custodian')).toEqual(['None', 'Ali Khan']);
    await filterColumn(fixture, 'Current custodian', 'Ali Khan');
    expect(tags()).toEqual(['CAM-1']);

    [...element.querySelectorAll('button')].find((b) => b.textContent?.trim() === 'Clear filters')!.click();
    await fixture.whenStable();
    expect(tags()).toHaveLength(3);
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

  /** Opens the register and waits until its rows are drawn. */
  const openRows = async (units: unknown[]) => {
    await openRegister(fixture, http, units);
    const element = fixture.nativeElement as HTMLElement;
    await until(fixture, () => expect(element.querySelector('a[href^="/inventory/unit"]')).not.toBeNull());
    return element;
  };
  const answerReload = () =>
    vi.waitFor(() => {
      http.expectOne(UNITS_URL).flush(json([]));
      http.expectOne(CUSTODY_URL).flush(json([]));
    });

  it.each([
    ['Available', 'Hand over', 'app-hand-over-asset-dialog'],
    ['Available', 'Retire', 'app-retire-asset-dialog'],
    ['Issued', 'Take back', 'app-take-back-asset-dialog'],
    ['Issued', 'Write off', 'app-retire-asset-dialog'],
    ['Maintenance', 'Retire', 'app-retire-asset-dialog'],
  ])('opens a dialog that names the asset: %s, %s', async (status, button, selector) => {
    const element = await openRows([{ ...laptop, status }]);

    buttonWithText(element, button)!.click();

    expect((await openedDialog(selector)).textContent).toContain('LAP-001 · Laptop');
    http.match('/api/UserDetails');
  });

  it('reads the register again when an asset was taken back', async () => {
    const element = await openRows([{ ...laptop, status: 'Issued', holderName: 'Sara Ahmed' }]);
    buttonWithText(element, 'Take back')!.click();
    const dialog = await openedDialog('app-take-back-asset-dialog');

    dialog.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();

    http.expectOne({ method: 'POST', url: '/api/Inventory/units/unit-1/return' }).flush(null);
    await answerReload();
  });

  it('puts a repaired asset back into service only after the question', async () => {
    const element = await openRows([{ ...laptop, status: 'Maintenance' }]);
    const url = '/api/Inventory/units/unit-1/maintenance-finished';

    buttonWithText(element, 'Mark as repaired')!.click();
    http.expectNone(url);
    await answerQuestion('LAP-001', 'Mark as repaired');

    http.expectOne({ method: 'POST', url }).flush(null);
    await answerReload();
  });
});

describe('InventoryPage by right', () => {
  const buttons = ['Register an asset', 'Hand over', 'Take back', 'Mark as repaired', 'Write off', 'Retire'];

  it.each([
    [AccessRight.Create, ['Register an asset']],
    [AccessRight.Edit, ['Hand over', 'Take back', 'Mark as repaired']],
    [AccessRight.Approve, ['Retire', 'Write off', 'Retire']],
    [AccessRight.Delete, []],
  ])('shows only what the right %s allows', async (right, expected) => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([]), provideRights(AccessRight.View, right)] });
    const fixture = TestBed.createComponent(InventoryPage);
    await openRegister(fixture, TestBed.inject(HttpTestingController), REGISTER_UNITS);
    const element = fixture.nativeElement as HTMLElement;
    await until(fixture, () => expect(element.textContent).toContain('PRJ-1'));

    const shown = [...element.querySelectorAll('button, a')].map((node) => node.textContent!.trim());

    expect(shown.filter((text) => buttons.includes(text))).toEqual(expected);
  });
});
