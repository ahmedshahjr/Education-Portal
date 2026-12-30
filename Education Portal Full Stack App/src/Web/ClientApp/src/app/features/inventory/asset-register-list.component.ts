import { ChangeDetectionStrategy, Component, computed, inject, input, output, TemplateRef, viewChild } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { RouterLink } from '@angular/router';
import { formatCalendarDate } from '../../core/i18n/calendar-date.pipe';
import { LocaleService } from '../../core/i18n/locale.service';
import { CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { MODULE_CODES } from '../../core/modules/modules.service';
import { HasRightDirective } from '../../shared/directives/has-right.directive';
import { StatusBadgeComponent } from '../../shared/components/status-badge/status-badge.component';
import { AccessRight, InventoryStatus, InventoryUnitDto } from '../../web-api-client';
import { formatCost, statusLabel, statusTone } from './inventory.logic';

/** The asset register of a campus (EDP-68). Each asset links to its own page and offers the changes its status allows. */
@Component({
  selector: 'app-asset-register-list',
  imports: [MatButtonModule, RouterLink, DataTableComponent, HasRightDirective, StatusBadgeComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './asset-register-list.component.html',
  styleUrl: './inventory.page.css',
})
export class AssetRegisterListComponent {
  private readonly locale = inject(LocaleService);

  /** The loaded assets, or null while they are loading. */
  readonly units = input.required<readonly InventoryUnitDto[] | null>();
  readonly campuses = input.required<readonly CampusOption[]>();

  /** The asset to hand over, take back, mark as repaired or take out of use. */
  readonly handOver = output<InventoryUnitDto>();
  readonly takeBack = output<InventoryUnitDto>();
  readonly repaired = output<InventoryUnitDto>();
  readonly retire = output<InventoryUnitDto>();

  protected readonly moduleInventory = MODULE_CODES.inventory;
  protected readonly rightEdit = AccessRight.Edit;
  protected readonly rightApprove = AccessRight.Approve;
  protected readonly status = InventoryStatus;

  private readonly statusCell = viewChild.required<TemplateRef<DataTableCellContext<InventoryUnitDto>>>('statusCell');
  private readonly openCell = viewChild.required<TemplateRef<DataTableCellContext<InventoryUnitDto>>>('openCell');

  /** The register columns, in the order of the ticket: asset tag, item, category, campus, custodian, warranty, status. */
  protected readonly columns = computed<DataTableColumn<InventoryUnitDto>[]>(() => [
    { key: 'serial', header: $localize`:@@inventory.column.assetTag:Asset tag / serial #`, valueFn: (u) => u.serialNumber, sortable: true },
    { key: 'name', header: $localize`:@@inventory.column.name:Item`, valueFn: (u) => u.name, sortable: true },
    { key: 'category', filter: true, header: $localize`:@@inventory.column.category:Category`, valueFn: (u) => u.category, sortable: true },
    { key: 'campus', filter: true, header: $localize`:@@inventory.column.campus:Campus`, valueFn: (u) => this.campusName(u.campusId), sortable: true },
    { key: 'holder', filter: true, header: $localize`:@@inventory.column.custodian:Current custodian`, valueFn: (u) => u.holderName ?? null },
    { key: 'warranty', header: $localize`:@@inventory.column.warrantyExpiry:Warranty expiry`, valueFn: (u) => formatCalendarDate(u.warrantyExpiresOn, this.locale.culture) || null, sortable: true },
    { key: 'status', filter: true, header: $localize`:@@inventory.column.status:Status`, valueFn: (u) => statusLabel(u.status), sortable: true, cell: this.statusCell() },
    {
      key: 'cost',
      header: $localize`:@@inventory.column.cost:Cost`,
      valueFn: (u) => formatCost(u.purchaseCost, this.locale.culture),
      sortable: true,
    },
    { key: 'purchasedOn', header: $localize`:@@inventory.column.purchasedOn:Purchased`, valueFn: (u) => formatCalendarDate(u.purchasedOn, this.locale.culture) || null, sortable: true },
    { key: 'open', header: $localize`:@@inventory.column.actions:Actions`, sortable: false, stickyEnd: true, cell: this.openCell() },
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
}
