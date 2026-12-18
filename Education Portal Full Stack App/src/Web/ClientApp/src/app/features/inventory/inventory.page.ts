import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { loadCampusOptions } from '../../shared/components/campus-filter/load-campus-options';
import { DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { ToastService } from '../../shared/services/toast.service';
import {
  CampusesClient,
  InventoryClient,
  InventoryStatus,
  InventoryUnitDto,
  IssueAssetCustodyCommand,
  RegisterInventoryUnitCommand,
  ReturnAssetCustodyCommand,
  UserDetailsClient,
  UserDetailsDto,
} from '../../web-api-client';
import {
  ASSET_CATEGORY_MAX_LENGTH,
  ASSET_NAME_MAX_LENGTH,
  CONDITION_MAX_LENGTH,
  SERIAL_NUMBER_MAX_LENGTH,
  statusLabel,
} from './inventory.logic';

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
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    DataTableComponent,
    EmptyStateComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './inventory.page.html',
  styleUrl: './inventory.page.css',
})
export class InventoryPage {
  private readonly inventory = inject(InventoryClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly peopleClient = inject(UserDetailsClient);
  private readonly formBuilder = inject(FormBuilder);
  private readonly toast = inject(ToastService);

  readonly campuses = signal<readonly CampusOption[]>([]);
  readonly people = signal<readonly UserDetailsDto[]>([]);
  readonly campusId = signal<string | null>(null);
  readonly units = signal<readonly InventoryUnitDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly saving = signal(false);

  /** Available assets can be issued; issued ones can be returned. */
  protected readonly available = computed(() => (this.units() ?? []).filter((u) => u.status === InventoryStatus.Available));
  protected readonly issued = computed(() => (this.units() ?? []).filter((u) => u.status === InventoryStatus.Issued));

  protected readonly columns: DataTableColumn<InventoryUnitDto>[] = [
    { key: 'serial', header: $localize`:@@inventory.column.serial:Serial number`, valueFn: (u) => u.serialNumber, sortable: true },
    { key: 'name', header: $localize`:@@inventory.column.name:Item`, valueFn: (u) => u.name, sortable: true },
    { key: 'category', header: $localize`:@@inventory.column.category:Category`, valueFn: (u) => u.category, sortable: true },
    { key: 'status', header: $localize`:@@inventory.column.status:Status`, valueFn: (u) => statusLabel(u.status), sortable: true },
    { key: 'holder', header: $localize`:@@inventory.column.holder:Held by`, valueFn: (u) => u.holderName ?? null },
  ];

  /** The register form. The limits are the server's, so a too-long value is shown in the field. */
  readonly registerForm = this.formBuilder.nonNullable.group({
    serialNumber: ['', [Validators.required, Validators.maxLength(SERIAL_NUMBER_MAX_LENGTH)]],
    name: ['', [Validators.required, Validators.maxLength(ASSET_NAME_MAX_LENGTH)]],
    category: ['', [Validators.required, Validators.maxLength(ASSET_CATEGORY_MAX_LENGTH)]],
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
  });

  protected readonly maxSerial = SERIAL_NUMBER_MAX_LENGTH;
  protected readonly maxName = ASSET_NAME_MAX_LENGTH;
  protected readonly maxCategory = ASSET_CATEGORY_MAX_LENGTH;
  protected readonly maxCondition = CONDITION_MAX_LENGTH;

  constructor() {
    this.peopleClient.getUserDetails(undefined).subscribe({
      next: (list) => this.people.set(list),
      error: () => this.people.set([]),
    });
    loadCampusOptions(this.campusesClient, this.campuses, (id) => this.selectCampus(id));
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
  }

  register(): void {
    const campus = this.campusId();
    if (campus === null || this.registerForm.invalid) {
      this.registerForm.markAllAsTouched();
      return;
    }

    const value = this.registerForm.getRawValue();
    this.saving.set(true);
    this.inventory.register(new RegisterInventoryUnitCommand({ campusId: campus, serialNumber: value.serialNumber, name: value.name, category: value.category })).subscribe({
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

    const unitId = this.retireForm.getRawValue().unitId;
    this.saving.set(true);
    this.inventory.retire(unitId).subscribe({
      next: () => {
        this.saving.set(false);
        this.retireForm.reset({ unitId: '' });
        this.toast.success($localize`:@@inventory.retired:The asset is retired.`);
        this.load();
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.toast.error(error);
      },
    });
  }
}
