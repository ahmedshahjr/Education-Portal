import { ChangeDetectionStrategy, Component, computed, inject, signal, TemplateRef, viewChild } from '@angular/core';
import { AbstractControl, FormBuilder, FormControl, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatFormFieldModule } from '@angular/material/form-field';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { loadCampusOptions } from '../../shared/components/campus-filter/load-campus-options';
import { LocaleService } from '../../core/i18n/locale.service';
import { formatCalendarDate } from '../../core/i18n/calendar-date.pipe';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge/status-badge.component';
import { ToastService } from '../../shared/services/toast.service';
import {
  ActiveAssetCustodyDto,
  AssetCustodyPeriodDto,
  CampusesClient,
  InventoryClient,
  InventoryStatus,
  InventoryUnitDto,
  IssueAssetCustodyCommand,
  RegisterInventoryUnitCommand,
  ReturnAssetCustodyCommand,
  UserDetailsClient,
  UserDetailsDto,
  WriteOffIssuedInventoryUnitCommand,
  RetireInventoryUnitCommand,
} from '../../web-api-client';
import {
  AssetRegisterFilter,
  filterAssets,
  holderDepartmentText,
  hrExitImpactLabel,
  statusLabel,
  statusTone,
  userTypeLabel,
} from './inventory.logic';
import {
  ASSET_CATEGORY_MAX_LENGTH,
  ASSET_NAME_MAX_LENGTH,
  CONDITION_MAX_LENGTH,
  PURCHASE_COST_MAX,
  SERIAL_NUMBER_MAX_LENGTH,
  RETIRE_REASON_MAX_LENGTH,
  WRITE_OFF_REASON_MAX_LENGTH,
} from './inventory.logic';

/** The warranty cannot end before the purchase: both dates are local midnight, so a plain comparison is exact. */
function warrantyNotBeforePurchase(control: AbstractControl): ValidationErrors | null {
  const bought = control.parent?.get('purchasedOn')?.value as Date | null | undefined;
  const warranty = control.value as Date | null;
  return bought && warranty && warranty < bought ? { warrantyBeforePurchase: true } : null;
}

/**
 * Serialized assets and custody (EDP-68): the asset register of a campus, with the holder of each issued asset. A form registers
 * an asset, another hands an available one to a staff member, and a third takes an issued one back. The server checks every rule
 * again; the forms mirror its limits first.
 */
@Component({
  selector: 'app-inventory-page',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatCheckboxModule,
    MatDatepickerModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    DataTableComponent,
    EmptyStateComponent,
    StatusBadgeComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  providers: [provideNativeDateAdapter()],
  templateUrl: './inventory.page.html',
  styleUrl: './inventory.page.css',
})
export class InventoryPage {
  private readonly inventory = inject(InventoryClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly peopleClient = inject(UserDetailsClient);
  private readonly formBuilder = inject(FormBuilder);
  private readonly toast = inject(ToastService);
  private readonly locale = inject(LocaleService);

  readonly campuses = signal<readonly CampusOption[]>([]);
  readonly people = signal<readonly UserDetailsDto[]>([]);
  readonly campusId = signal<string | null>(null);
  readonly units = signal<readonly InventoryUnitDto[] | null>(null);
  /** The assets staff hold now on the chosen campus, with the days held and the HR exit impact. */
  readonly custody = signal<readonly ActiveAssetCustodyDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly saving = signal(false);

  /** The register filters. They apply to the loaded assets; the search box of the table searches every column. */
  readonly statusFilter = signal<InventoryStatus | null>(null);
  readonly categoryFilter = signal<string | null>(null);
  readonly holderFilter = signal<string | null>(null);
  readonly maxRetireReason = RETIRE_REASON_MAX_LENGTH;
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

  /** The asset whose profile and custody timeline are shown. */
  readonly selectedUnit = computed(() => (this.units() ?? []).find((u) => u.id === this.historyUnitId()) ?? null);

  /** Available assets can be issued; issued ones can be returned. */
  protected readonly available = computed(() => (this.units() ?? []).filter((u) => u.status === InventoryStatus.Available));
  protected readonly issued = computed(() => (this.units() ?? []).filter((u) => u.status === InventoryStatus.Issued));

  /** The cell templates of the two tables, drawn from the page template (badges for status and HR exit). */
  private readonly statusCell = viewChild.required<TemplateRef<DataTableCellContext<InventoryUnitDto>>>('statusCell');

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
      valueFn: (u) => this.formatCost(u.purchaseCost),
      sortable: true,
    },
    { key: 'purchasedOn', header: $localize`:@@inventory.column.purchasedOn:Purchased`, valueFn: (u) => formatCalendarDate(u.purchasedOn, this.locale.culture) || null, sortable: true },
  ]);

  /** The HR exit badge cell, drawn from the page template (development, EDP-68 #517). */
  private readonly hrExitCell = viewChild.required<TemplateRef<DataTableCellContext<ActiveAssetCustodyDto>>>('hrExitCell');

  protected readonly hrExitImpactLabel = hrExitImpactLabel;

  /** The active custody list: staff name, department, asset tag, item, issued date, days held, HR exit impact. */
  protected readonly custodyColumns = computed<DataTableColumn<ActiveAssetCustodyDto>[]>(() => [
    { key: 'holder', header: $localize`:@@inventory.custody.column.holder:Staff name`, valueFn: (r) => r.holderName, sortable: true },
    {
      key: 'department',
      header: $localize`:@@inventory.custody.column.department:Department`,
      valueFn: (r) => holderDepartmentText(r.holderDepartment),
      sortable: true,
    },
    { key: 'userType', header: $localize`:@@inventory.custody.column.userType:Staff type`, valueFn: (r) => userTypeLabel(r.holderUserType), sortable: true },
    { key: 'serial', header: $localize`:@@inventory.column.assetTag:Asset tag / serial #`, valueFn: (r) => r.serialNumber, sortable: true },
    { key: 'name', header: $localize`:@@inventory.column.name:Item`, valueFn: (r) => r.name, sortable: true },
    { key: 'issued', header: $localize`:@@inventory.custody.column.issued:Issued date`, valueFn: (r) => formatCalendarDate(r.issuedOn, this.locale.culture), sortable: true },
    { key: 'daysHeld', header: $localize`:@@inventory.custody.column.daysHeld:Days held`, valueFn: (r) => r.daysHeld, sortable: true },
    { key: 'hrExit', header: $localize`:@@inventory.custody.column.hrExit:HR exit impact`, valueFn: (r) => hrExitImpactLabel(r.blocksHrExit), sortable: true, cell: this.hrExitCell() },
  ]);
  /** The badge helper the status cell uses. */
  protected readonly statusTone = statusTone;

  /** The asset whose custody history is shown, and its periods as table rows (dates in the page culture). */
  readonly historyUnitId = signal<string | null>(null);
  readonly history = signal<readonly CustodyPeriodRow[] | null>(null);
  protected readonly historyColumns: DataTableColumn<CustodyPeriodRow>[] = [
    { key: 'holder', header: $localize`:@@inventory.history.holder:Held by`, valueFn: (r) => r.holderName, sortable: true },
    { key: 'issued', header: $localize`:@@inventory.history.issued:Handed over`, valueFn: (r) => r.issued, sortable: true },
    { key: 'issueCondition', header: $localize`:@@inventory.history.handoverCondition:Condition at handover`, valueFn: (r) => r.issueCondition },
    { key: 'returned', header: $localize`:@@inventory.history.returned:Taken back`, valueFn: (r) => r.returned, sortable: true },
    { key: 'returnCondition', header: $localize`:@@inventory.history.returnCondition:Condition at return`, valueFn: (r) => r.returnCondition },
  ];

  /** The register form. The limits are the server's, so a too-long value is shown in the field. */
  readonly registerForm = this.formBuilder.nonNullable.group({
    serialNumber: ['', [Validators.required, Validators.maxLength(SERIAL_NUMBER_MAX_LENGTH)]],
    name: ['', [Validators.required, Validators.maxLength(ASSET_NAME_MAX_LENGTH)]],
    category: ['', [Validators.required, Validators.maxLength(ASSET_CATEGORY_MAX_LENGTH)]],
    purchaseCost: new FormControl<number | null>(null, [Validators.min(0), Validators.max(PURCHASE_COST_MAX)]),
    purchasedOn: new FormControl<Date | null>(null),
    warrantyExpiresOn: new FormControl<Date | null>(null, [warrantyNotBeforePurchase]),
  });

  /** The issue form: an available asset, the staff member's id and the condition at handover. */
  readonly issueForm = this.formBuilder.nonNullable.group({
    unitId: ['', Validators.required],
    holderId: ['', Validators.required],
    issueCondition: ['', [Validators.required, Validators.maxLength(CONDITION_MAX_LENGTH)]],
  });

  /** The return form: an issued asset, the inspection result and whether it needs a repair. */
  protected readonly returnForm = this.formBuilder.nonNullable.group({
    unitId: ['', Validators.required],
    returnCondition: ['', [Validators.maxLength(CONDITION_MAX_LENGTH)]],
    needsRepair: [false],
  });

  /** Assets in maintenance can be marked repaired; any asset not issued or retired can be retired for disposal. */
  protected readonly inMaintenance = computed(() => (this.units() ?? []).filter((u) => u.status === InventoryStatus.Maintenance));
  readonly retirable = computed(() =>
    (this.units() ?? []).filter((u) => u.status === InventoryStatus.Available || u.status === InventoryStatus.Maintenance),
  );

  /** The maintenance form: an asset in maintenance that is now repaired. */
  readonly maintenanceForm = this.formBuilder.nonNullable.group({
    unitId: ['', Validators.required],
  });

  /** The disposal form: an asset that is retired for good (write-off or disposal). */
  readonly retireForm = this.formBuilder.nonNullable.group({
    unitId: ['', Validators.required],
    reason: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(RETIRE_REASON_MAX_LENGTH)]],
  });

  /** Writing off an asset that is still held: the holder's custody closes with this reason. The reason is mandatory. */
  readonly writeOffForm = this.formBuilder.nonNullable.group({
    unitId: ['', Validators.required],
    reason: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(WRITE_OFF_REASON_MAX_LENGTH)]],
  });

  protected readonly maxWriteOffReason = WRITE_OFF_REASON_MAX_LENGTH;

  protected readonly maxSerial = SERIAL_NUMBER_MAX_LENGTH;
  protected readonly maxName = ASSET_NAME_MAX_LENGTH;
  protected readonly maxCategory = ASSET_CATEGORY_MAX_LENGTH;
  protected readonly maxCondition = CONDITION_MAX_LENGTH;
  protected readonly maxPurchaseCost = PURCHASE_COST_MAX;

  constructor() {
    this.peopleClient.getUserDetails(undefined).subscribe({
      next: (list) => this.people.set(list),
      error: () => this.people.set([]),
    });
    loadCampusOptions(this.campusesClient, this.campuses, (id) => this.selectCampus(id));
  }

  /** The campus name for the register's campus column. */
  protected campusName(campusId: string): string {
    return this.campuses().find((campus) => campus.id === campusId)?.name ?? '';
  }

  /** The cost as text in the page culture, or null when none is recorded. */
  formatCost(cost: number | null | undefined): string | null {
    return cost === undefined || cost === null ? null : new Intl.NumberFormat(this.locale.culture, { minimumFractionDigits: 2 }).format(cost);
  }

  protected statusText(status: InventoryStatus): string {
    return statusLabel(status);
  }

  protected formatDate(value: Date): string {
    return formatCalendarDate(value, this.locale.culture);
  }

  protected readonly notRecorded = $localize`:@@inventory.profile.notRecorded:Not recorded`;
  protected readonly notHeld = $localize`:@@inventory.profile.notHeld:Not held`;

  clearFilters(): void {
    this.statusFilter.set(null);
    this.categoryFilter.set(null);
    this.holderFilter.set(null);
  }

  selectCampus(id: string): void {
    this.campusId.set(id);
    this.load();
  }

  protected load(): void {
    const campus = this.campusId();
    if (campus === null) {
      return;
    }

    this.loadError.set(null);
    this.inventory.getUnits(campus, undefined).subscribe({
      next: (units) => this.units.set(units),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
    this.inventory.getActiveCustody(campus).subscribe({
      next: (held) => this.custody.set(held),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  /** Shows the custody history of the chosen asset, newest hand-over first. */
  showHistory(unitId: string): void {
    this.historyUnitId.set(unitId);
    this.history.set(null);
    this.inventory.getCustodyHistory(unitId).subscribe({
      next: (periods) => this.history.set(periods.map((period) => this.toRow(period))),
      error: (error: unknown) => {
        this.historyUnitId.set(null);
        this.toast.error(error);
      },
    });
  }

  private toRow(period: AssetCustodyPeriodDto): CustodyPeriodRow {
    const culture = this.locale.culture;
    return {
      holderName: period.holderName,
      issued: formatCalendarDate(period.issuedOn, culture),
      issueCondition: period.issueCondition,
      returned: formatCalendarDate(period.returnedOn, culture) || $localize`:@@inventory.history.notReturned:Still with the holder`,
      returnCondition: period.returnCondition ?? '',
    };
  }

  register(): void {
    const campus = this.campusId();
    if (campus === null || this.registerForm.invalid) {
      this.registerForm.markAllAsTouched();
      return;
    }

    const value = this.registerForm.getRawValue();
    this.saving.set(true);
    this.inventory.register(new RegisterInventoryUnitCommand({
        campusId: campus,
        serialNumber: value.serialNumber,
        name: value.name,
        category: value.category,
        purchaseCost: value.purchaseCost ?? undefined,
        purchasedOn: value.purchasedOn ?? undefined,
        warrantyExpiresOn: value.warrantyExpiresOn ?? undefined,
      })).subscribe({
      next: () => {
        this.saving.set(false);
        this.registerForm.reset();
        this.toast.success($localize`:@@inventory.registered:The asset is registered.`);
        this.load();
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.toast.error(error);
      },
    });
  }

  issue(): void {
    if (this.issueForm.invalid) {
      this.issueForm.markAllAsTouched();
      return;
    }

    const value = this.issueForm.getRawValue();
    this.saving.set(true);
    this.inventory.issue(value.unitId, new IssueAssetCustodyCommand({ holderId: value.holderId, issueCondition: value.issueCondition })).subscribe({
      next: () => {
        this.saving.set(false);
        this.issueForm.reset();
        this.toast.success($localize`:@@inventory.issued:The asset is handed over.`);
        this.load();
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.toast.error(error);
      },
    });
  }

  protected returnAsset(): void {
    if (this.returnForm.invalid) {
      this.returnForm.markAllAsTouched();
      return;
    }

    const value = this.returnForm.getRawValue();
    this.saving.set(true);
    this.inventory.return(value.unitId, new ReturnAssetCustodyCommand({ returnCondition: value.returnCondition || undefined, needsRepair: value.needsRepair })).subscribe({
      next: () => {
        this.saving.set(false);
        this.returnForm.reset({ unitId: '', returnCondition: '', needsRepair: false });
        this.toast.success($localize`:@@inventory.returned:The asset is returned.`);
        this.load();
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.toast.error(error);
      },
    });
  }

  finishMaintenance(): void {
    if (this.maintenanceForm.invalid) {
      this.maintenanceForm.markAllAsTouched();
      return;
    }

    const unitId = this.maintenanceForm.getRawValue().unitId;
    this.saving.set(true);
    this.inventory.finishMaintenance(unitId).subscribe({
      next: () => {
        this.saving.set(false);
        this.maintenanceForm.reset({ unitId: '' });
        this.toast.success($localize`:@@inventory.maintenanceDone:The asset is repaired and available.`);
        this.load();
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.toast.error(error);
      },
    });
  }

  retire(): void {
    if (this.retireForm.invalid) {
      this.retireForm.markAllAsTouched();
      return;
    }

    const { unitId, reason } = this.retireForm.getRawValue();
    this.saving.set(true);
    this.inventory.retire(unitId, new RetireInventoryUnitCommand({ unitId, reason })).subscribe({
      next: () => {
        this.saving.set(false);
        this.retireForm.reset({ unitId: '', reason: '' });
        this.toast.success($localize`:@@inventory.retired:The asset is retired.`);
        this.load();
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.toast.error(error);
      },
    });
  }

  writeOff(): void {
    if (this.writeOffForm.invalid) {
      this.writeOffForm.markAllAsTouched();
      return;
    }

    const value = this.writeOffForm.getRawValue();
    this.saving.set(true);
    this.inventory.writeOffIssued(value.unitId, new WriteOffIssuedInventoryUnitCommand({ unitId: value.unitId, reason: value.reason })).subscribe({
      next: () => {
        this.saving.set(false);
        this.writeOffForm.reset({ unitId: '', reason: '' });
        this.toast.success($localize`:@@inventory.writtenOff:The asset is written off and the holder is cleared.`);
        this.load();
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.toast.error(error);
      },
    });
  }
}

/** One custody period as shown in the history table. */
interface CustodyPeriodRow {
  holderName: string;
  issued: string;
  issueCondition: string;
  returned: string;
  returnCondition: string;
}
