import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { loadCampusOptions } from '../../shared/components/campus-filter/load-campus-options';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { ActiveAssetCustodyDto, CampusesClient, InventoryClient, InventoryUnitDto, UserDetailsClient, UserDetailsDto } from '../../web-api-client';
import { AssetCustodyFormsComponent } from './asset-custody-forms.component';
import { AssetCustodyListComponent } from './asset-custody-list.component';
import { AssetRegisterFormComponent } from './asset-register-form.component';
import { AssetRegisterListComponent } from './asset-register-list.component';
import { AssetServiceFormsComponent } from './asset-service-forms.component';

/**
 * Serialized assets and custody (EDP-68): loads the register and the custody of the chosen campus and lays out the lists and
 * forms that work on them. The server checks every rule again; the forms mirror its limits first.
 */
@Component({
  selector: 'app-inventory-page',
  imports: [
    MatCardModule,
    MatFormFieldModule,
    MatSelectModule,
    EmptyStateComponent,
    AssetRegisterListComponent,
    AssetCustodyListComponent,
    AssetRegisterFormComponent,
    AssetCustodyFormsComponent,
    AssetServiceFormsComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './inventory.page.html',
  styleUrl: './inventory.page.css',
})
export class InventoryPage {
  private readonly inventory = inject(InventoryClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly peopleClient = inject(UserDetailsClient);

  readonly campuses = signal<readonly CampusOption[]>([]);
  readonly people = signal<readonly UserDetailsDto[]>([]);
  readonly campusId = signal<string | null>(null);
  readonly units = signal<readonly InventoryUnitDto[] | null>(null);
  /** The assets staff hold now on the chosen campus, with the days held and the HR exit impact. */
  readonly custody = signal<readonly ActiveAssetCustodyDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly saving = signal(false);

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
    this.inventory.getActiveCustody(campus).subscribe({
      next: (held) => this.custody.set(held),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }
}
