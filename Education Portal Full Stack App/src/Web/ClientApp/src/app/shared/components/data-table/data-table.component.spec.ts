import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { columnFilter, columnFilterChoices, filterColumn } from '../../testing/column-filter';
import { DataTableColumn, DataTableComponent, DataTableFilters } from './data-table.component';

interface Bus {
  readonly plate: string;
  readonly route: string;
  readonly state: 'Running' | 'Repair';
  readonly until?: string;
}

const BUSES: readonly Bus[] = [
  { plate: 'BUS-1', route: 'North', state: 'Running' },
  { plate: 'BUS-2', route: 'South', state: 'Repair', until: '5 Jan' },
  { plate: 'BUS-3', route: 'South', state: 'Running' },
  { plate: 'BUS-4', route: '', state: 'Repair', until: '9 Jan' },
];

@Component({
  selector: 'app-bus-list',
  imports: [DataTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<app-data-table [data]="buses()" [columns]="columns" [searchable]="searchable()" [pageSize]="pageSize()" [(columnFilters)]="filters" emptyTitle="No buses yet" />`,
})
class BusListComponent {
  readonly buses = signal<readonly Bus[]>(BUSES);
  readonly searchable = signal(true);
  readonly pageSize = signal(10);
  readonly filters = signal<DataTableFilters>({});
  readonly columns: DataTableColumn<Bus>[] = [
    { key: 'plate', header: 'Plate' },
    { key: 'route', header: 'Route', filter: true },
    { key: 'state', header: 'State', filter: (bus) => bus.state, valueFn: (bus) => (bus.until ? `${bus.state} until ${bus.until}` : bus.state) },
  ];
}

describe('DataTableComponent column filters', () => {
  let fixture: ComponentFixture<BusListComponent>;
  let element: HTMLElement;

  const plates = () => [...element.querySelectorAll('tr.mat-mdc-row td:first-child')].map((cell) => cell.textContent?.trim());
  const button = (text: string) => [...element.querySelectorAll('button')].find((b) => b.textContent?.trim() === text);

  async function click(text: string) {
    button(text)!.click();
    await fixture.whenStable();
  }

  async function search(text: string) {
    const input = element.querySelector<HTMLInputElement>('input[type="search"]')!;
    input.value = text;
    input.dispatchEvent(new Event('input'));
    await vi.waitFor(async () => {
      await fixture.whenStable();
      expect(fixture.debugElement.children[0].componentInstance.searchTerm()).toBe(text);
    });
    await fixture.whenStable();
  }

  beforeEach(async () => {
    fixture = TestBed.createComponent(BusListComponent);
    element = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
  });

  it('puts a dropdown on the header of a filtered column only', () => {
    const headers = [...element.querySelectorAll('th')];

    expect(headers.map((th) => th.querySelector('mat-select')?.getAttribute('aria-label') ?? null)).toEqual([null, 'Filter by Route', 'Filter by State']);
  });

  it('offers each value once, and None for an empty one', async () => {
    expect(await columnFilterChoices(fixture, 'Route')).toEqual(['None', 'North', 'South']);
  });

  it('offers the value the column names when the cell shows more', async () => {
    expect(await columnFilterChoices(fixture, 'State')).toEqual(['Repair', 'Running']);

    await filterColumn(fixture, 'State', 'Repair');

    expect(plates()).toEqual(['BUS-2', 'BUS-4']);
  });

  it('shows the rows of every ticked value and how many are ticked', async () => {
    await filterColumn(fixture, 'Route', 'North', 'None');

    expect(plates()).toEqual(['BUS-1', 'BUS-4']);
    expect(await (await columnFilter(fixture, 'Route')).getValueText()).toBe('2');
  });

  it('applies the filters of two columns and the search together', async () => {
    await filterColumn(fixture, 'Route', 'South');
    await filterColumn(fixture, 'State', 'Running');
    expect(plates()).toEqual(['BUS-3']);

    await filterColumn(fixture, 'State');
    await search('bus-2');
    expect(plates()).toEqual(['BUS-2']);
  });

  it('does not sort the column when its filter is opened', async () => {
    const select = await columnFilter(fixture, 'Route');
    await select.open();
    await select.close();

    expect([...element.querySelectorAll('[aria-sort]')].map((h) => h.getAttribute('aria-sort'))).not.toContain('ascending');
  });

  it('sorts a filtered column when its name is clicked', async () => {
    const name = [...element.querySelectorAll<HTMLElement>('th .mat-sort-header-container')].find((h) => h.textContent?.includes('Plate'))!;
    const state = [...element.querySelectorAll<HTMLElement>('th .mat-sort-header-container')].find((h) => h.textContent?.includes('State'))!;
    name.click();
    name.click();
    await fixture.whenStable();
    expect(plates()).toEqual(['BUS-4', 'BUS-3', 'BUS-2', 'BUS-1']);

    state.click();
    await fixture.whenStable();
    expect(plates()[0]).toBe('BUS-2');
  });

  it('shows the clear button only while a filter is on, and it brings every row back', async () => {
    expect(button('Clear filters')).toBeUndefined();

    await filterColumn(fixture, 'Route', 'North');
    await click('Clear filters');

    expect(plates()).toHaveLength(4);
    expect(button('Clear filters')).toBeUndefined();
  });

  it('keeps the clear button on a table without a search box', async () => {
    fixture.componentInstance.searchable.set(false);
    await filterColumn(fixture, 'Route', 'North');

    expect(button('Clear filters')).toBeDefined();
  });

  it('keeps the headers when the filters leave no row, so they can be changed', async () => {
    await filterColumn(fixture, 'Route', 'North');
    await filterColumn(fixture, 'State', 'Repair');

    expect(plates()).toEqual([]);
    expect(element.textContent).toContain('No matching rows');
    expect(element.textContent).not.toContain('No buses yet');

    await filterColumn(fixture, 'State', 'Running');
    expect(plates()).toEqual(['BUS-1']);
  });

  it('opens already filtered when the page presets a filter', async () => {
    fixture.componentInstance.filters.set({ state: ['Repair'] });
    await fixture.whenStable();

    expect(plates()).toEqual(['BUS-2', 'BUS-4']);
  });

  it('still offers a ticked value after its last row is gone, so it can be unticked', async () => {
    await filterColumn(fixture, 'Route', 'North');
    fixture.componentInstance.buses.set(BUSES.slice(1));
    await fixture.whenStable();

    expect(plates()).toEqual([]);
    expect(await columnFilterChoices(fixture, 'Route')).toEqual(['None', 'North', 'South']);
  });

  it('shows the first page of the filtered rows when a later page was open', async () => {
    fixture.componentInstance.pageSize.set(2);
    await fixture.whenStable();
    element.querySelector<HTMLButtonElement>('.mat-mdc-paginator-navigation-next')!.click();
    await fixture.whenStable();
    expect(plates()).toEqual(['BUS-3', 'BUS-4']);

    await filterColumn(fixture, 'Route', 'North');

    expect(plates()).toEqual(['BUS-1']);
  });

  it('shows the page own empty message when there are no rows at all', async () => {
    fixture.componentInstance.buses.set([]);
    await fixture.whenStable();

    expect(element.textContent).toContain('No buses yet');
    expect(element.querySelector('table')).toBeNull();
  });
});
