import { ChangeDetectionStrategy, Component, computed, inject, input, signal, TemplateRef, viewChild } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { RouterLink } from '@angular/router';
import { formatCalendarDate } from '../../core/i18n/calendar-date.pipe';
import { LocaleService } from '../../core/i18n/locale.service';
import { CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge/status-badge.component';
import { InventoryStatus, InventoryUnitDto } from '../../web-api-client';
import { filterAssets, formatCost, statusLabel, statusTone } from './inventory.logic';

/** The asset register of a campus with its filters (EDP-68). Each asset links to its own page. */
@Component({
  selector: 'app-asset-register-list',
  imports: [MatButtonModule, MatFormFieldModule, MatSelectModule, RouterLink, DataTableComponent, StatusBadgeComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './asset-register-list.component.html',
  styleUrl: './inventory.page.css',
})
export class AssetRegisterListComponent {
  private readonly locale = inject(LocaleService);

  /** The loaded assets, or null while they are loading. */
  readonly units = input.required<readonly InventoryUnitDto[] | null>();
  readonly campuses = input.required<readonly CampusOption[]>();

  /** The register filters. They apply to the loaded assets; the search box of the table searches every column. */
  readonly statusFilter = signal<InventoryStatus | null>(null);
  readonly categoryFilter = signal<string | null>(null);
  readonly holderFilter = signal<string | null>(null);
  readonly statuses = [InventoryStatus.Available, InventoryStatus.Issued, InventoryStatus.Maintenance, InventoryStatus.Retired];
  /** The distinct categories and custodians of the loaded assets, for the filter choices. */
  readonly categories = computed(() => [...new Set((this.units() ?? []).map((u) => u.category))].sort((a, b) => a.localeCompare(b)));
  readonly custodians = computed(() => {
    const holders = new Map<string, string>();
    for (const unit of this.units() ?? []) {
      if (unit.holderId && unit.holderName) {
        holders.set(unit.holderId, unit.holderName);
      }
    }
    return [...holders].map(([id, name]) => ({ id, name })).sort((a, b) => a.name.localeCompare(b.name));
  });
  readonly filteredUnits = computed(() =>
    filterAssets(this.units() ?? [], { status: this.statusFilter(), category: this.categoryFilter(), holderId: this.holderFilter() }),
  );
  readonly anyFilter = computed(() => this.statusFilter() !== null || this.categoryFilter() !== null || this.holderFilter() !== null);

  private readonly statusCell = viewChild.required<TemplateRef<DataTableCellContext<InventoryUnitDto>>>('statusCell');
  private readonly openCell = viewChild.required<TemplateRef<DataTableCellContext<InventoryUnitDto>>>('openCell');

  /** The register columns, in the order of the ticket: asset tag, item, category, campus, custodian, warranty, status. */
  protected readonly columns = computed<DataTableColumn<InventoryUnitDto>[]>(() => [
    { key: 'serial', header: $localize`:@@inventory.column.assetTag:Asset tag / serial #`, valueFn: (u) => u.serialNumber, sortable: true },
    { key: 'name', header: $localize`:@@inventory.column.name:Item`, valueFn: (u) => u.name, sortable: true },
    { key: 'category', header: $localize`:@@inventory.column.category:Category`, valueFn: (u) => u.category, sortable: true },
    { key: 'campus', header: $localize`:@@inventory.column.campus:Campus`, valueFn: (u) => this.campusName(u.campusId), sortable: true },
    { key: 'holder', header: $localize`:@@inventory.column.custodian:Current custodian`, valueFn: (u) => u.holderName ?? null },
    { key: 'warranty', header: $localize`:@@inventory.column.warrantyExpiry:Warranty expiry`, valueFn: (u) => formatCalendarDate(u.warrantyExpiresOn, this.locale.culture) || null, sortable: true },
    { key: 'status', header: $localize`:@@inventory.column.status:Status`, valueFn: (u) => statusLabel(u.status), sortable: true, cell: this.statusCell() },
    {
      key: 'cost',
      header: $localize`:@@inventory.column.cost:Cost`,
      valueFn: (u) => formatCost(u.purchaseCost, this.locale.culture),
      sortable: true,
    },
    { key: 'purchasedOn', header: $localize`:@@inventory.column.purchasedOn:Purchased`, valueFn: (u) => formatCalendarDate(u.purchasedOn, this.locale.culture) || null, sortable: true },
    { key: 'open', header: $localize`:@@inventory.column.actions:Actions`, sortable: false, cell: this.openCell() },
  ]);

  /** The campus name for the register's campus column. */
  protected campusName(campusId: string): string {
    return this.campuses().find((campus) => campus.id === campusId)?.name ?? '';
  }

  protected statusText(status: InventoryStatus): string {
    return statusLabel(status);
  }

  /** The badge helper the status cell uses. */
  protected readonly statusTone = statusTone;

  clearFilters(): void {
    this.statusFilter.set(null);
    this.categoryFilter.set(null);
    this.holderFilter.set(null);
  }
}
