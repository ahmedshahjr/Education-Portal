import { ChangeDetectionStrategy, Component, computed, inject, input, TemplateRef, viewChild } from '@angular/core';
import { formatCalendarDate } from '../../core/i18n/calendar-date.pipe';
import { LocaleService } from '../../core/i18n/locale.service';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { ActiveAssetCustodyDto } from '../../web-api-client';
import { holderDepartmentText, hrExitImpactLabel, userTypeLabel } from './inventory.logic';

/** The assets staff hold now on a campus, with the days held and the HR exit impact (EDP-68). */
@Component({
  selector: 'app-asset-custody-list',
  imports: [DataTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './asset-custody-list.component.html',
  styleUrl: './inventory.page.css',
})
export class AssetCustodyListComponent {
  private readonly locale = inject(LocaleService);

  /** The assets held now, or null while they are loading. */
  readonly custody = input.required<readonly ActiveAssetCustodyDto[] | null>();

  /** The HR exit badge cell, drawn from the page template (development, EDP-68 #517). */
  private readonly hrExitCell = viewChild.required<TemplateRef<DataTableCellContext<ActiveAssetCustodyDto>>>('hrExitCell');

  protected readonly hrExitImpactLabel = hrExitImpactLabel;

  /** The active custody list: staff name, department, asset tag, item, issued date, days held, HR exit impact. */
  protected readonly custodyColumns = computed<DataTableColumn<ActiveAssetCustodyDto>[]>(() => [
    { key: 'holder', header: $localize`:@@inventory.custody.column.holder:Staff name`, valueFn: (r) => r.holderName, sortable: true },
    {
      key: 'department', filter: true,
      header: $localize`:@@inventory.custody.column.department:Department`,
      valueFn: (r) => holderDepartmentText(r.holderDepartment),
      sortable: true,
    },
    { key: 'userType', filter: true, header: $localize`:@@inventory.custody.column.userType:Staff type`, valueFn: (r) => userTypeLabel(r.holderUserType), sortable: true },
    { key: 'serial', header: $localize`:@@inventory.column.assetTag:Asset tag / serial #`, valueFn: (r) => r.serialNumber, sortable: true },
    { key: 'name', header: $localize`:@@inventory.column.name:Item`, valueFn: (r) => r.name, sortable: true },
    { key: 'issued', header: $localize`:@@inventory.custody.column.issued:Issued date`, valueFn: (r) => formatCalendarDate(r.issuedOn, this.locale.culture), sortable: true },
    { key: 'daysHeld', header: $localize`:@@inventory.custody.column.daysHeld:Days held`, valueFn: (r) => r.daysHeld, sortable: true },
    { key: 'hrExit', filter: true, header: $localize`:@@inventory.custody.column.hrExit:HR exit impact`, valueFn: (r) => hrExitImpactLabel(r.blocksHrExit), sortable: true, cell: this.hrExitCell() },
  ]);
}
