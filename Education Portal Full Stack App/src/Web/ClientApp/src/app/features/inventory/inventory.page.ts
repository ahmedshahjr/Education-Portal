import { ComponentType } from '@angular/cdk/portal';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { ActivatedRoute } from '@angular/router';
import { problemMessages } from '../../core/http/problem-details';
import { MODULE_CODES } from '../../core/modules/modules.service';
import { CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { loadCampusOptions } from '../../shared/components/campus-filter/load-campus-options';
import { ConfirmationService } from '../../shared/components/confirm-dialog/confirmation.service';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { FORM_DIALOG, SIDE_DRAWER_DIALOG } from '../../shared/components/entity-form/form-dialog.component';
import { AssetFormPage } from './asset-form.page';
import { HasRightDirective } from '../../shared/directives/has-right.directive';
import { ToastService } from '../../shared/services/toast.service';
import { AccessRight, ActiveAssetCustodyDto, CampusesClient, InventoryClient, InventoryUnitDto } from '../../web-api-client';
import { AssetCustodyListComponent } from './asset-custody-list.component';
import { AssetRegisterListComponent } from './asset-register-list.component';
import { HandOverAssetDialog } from './hand-over-asset.dialog';
import { RetireAssetDialog } from './retire-asset.dialog';
import { TakeBackAssetDialog } from './take-back-asset.dialog';
import { CreateFabComponent } from '../../shared/components/create-fab/create-fab.component';

/**
 * Serialized assets and custody (EDP-68): loads the register and the custody of the chosen campus. Each change of an
 * asset opens its own dialog, and a new asset its own page. The server checks every rule again.
 */
@Component({
  selector: 'app-inventory-page',
  imports: [
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatSelectModule,
    EmptyStateComponent,
    HasRightDirective,
    AssetRegisterListComponent,
    AssetCustodyListComponent,
    CreateFabComponent,],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './inventory.page.html',
  styleUrl: './inventory.page.css',
})
export class InventoryPage {
  protected readonly fabModule = MODULE_CODES.inventory;
  private readonly inventory = inject(InventoryClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly dialog = inject(MatDialog);
  private readonly confirmation = inject(ConfirmationService);
  private readonly toast = inject(ToastService);

  protected readonly moduleInventory = MODULE_CODES.inventory;
  protected readonly rightCreate = AccessRight.Create;

  readonly campuses = signal<readonly CampusOption[]>([]);
  readonly campusId = signal<string | null>(null);
  readonly units = signal<readonly InventoryUnitDto[] | null>(null);
  /** The assets staff hold now on the chosen campus, with the days held and the HR exit impact. */
  readonly custody = signal<readonly ActiveAssetCustodyDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);

  constructor() {
    loadCampusOptions(this.campusesClient, this.campuses, (id) => this.selectCampus(id), inject(ActivatedRoute).snapshot.queryParamMap.get('campusId'));
  }

  selectCampus(id: string): void {
    this.campusId.set(id);
    this.load();
  }

  protected registerAsset(): void {
    this.dialog
      .open<AssetFormPage, { campusId?: string | null }, boolean>(AssetFormPage, { ...SIDE_DRAWER_DIALOG, data: { campusId: this.campusId() } })
      .afterClosed()
      .subscribe((saved) => {
        if (saved) {
          this.load();
        }
      });
  }

  protected handOver(unit: InventoryUnitDto): void {
    this.change(HandOverAssetDialog, unit);
  }

  protected takeBack(unit: InventoryUnitDto): void {
    this.change(TakeBackAssetDialog, unit);
  }

  protected retire(unit: InventoryUnitDto): void {
    this.change(RetireAssetDialog, unit);
  }

  /** Asks first, then puts a repaired asset back into service. */
  protected confirmRepaired(unit: InventoryUnitDto): void {
    this.confirmation
      .ask({
        kind: 'question',
        title: $localize`:@@inventory.repairedTitle:Mark this asset as repaired?`,
        item: `${unit.serialNumber} · ${unit.name}`,
        message: $localize`:@@inventory.repairedMessage:It becomes available and can be handed over again.`,
        confirmLabel: $localize`:@@inventory.markRepaired:Mark as repaired`,
      })
      .subscribe((confirmed) => {
        if (confirmed) {
          this.finishMaintenance(unit.id);
        }
      });
  }

  private finishMaintenance(unitId: string): void {
    this.inventory.finishMaintenance(unitId).subscribe({
      next: () => {
        this.toast.success($localize`:@@inventory.maintenanceDone:The asset is repaired and available.`);
        this.load();
      },
      error: (error: unknown) => this.toast.error(error),
    });
  }

  /** Opens a form for one asset and reads the register again when it was saved. */
  private change(form: ComponentType<unknown>, unit: InventoryUnitDto): void {
    this.dialog
      .open<unknown, InventoryUnitDto, boolean>(form, { ...FORM_DIALOG, data: unit })
      .afterClosed()
      .subscribe((saved) => {
        if (saved) {
          this.load();
        }
      });
  }

  private load(): void {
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
}
