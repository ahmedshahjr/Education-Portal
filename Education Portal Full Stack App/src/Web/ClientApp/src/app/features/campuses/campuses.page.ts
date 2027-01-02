import { ChangeDetectionStrategy, Component, computed, inject, signal, TemplateRef, viewChild } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { Router } from '@angular/router';
import { ToastService } from '../../shared/services/toast.service';
import { Observable } from 'rxjs';
import { CampusDetailsDialogComponent } from './campus-details-dialog.component';
import { CampusScopeService } from '../../core/campus/campus-scope.service';
import { HasRightDirective } from '../../shared/directives/has-right.directive';
import { problemMessages } from '../../core/http/problem-details';
import { AppIconComponent } from '../../shared/components/app-icon/app-icon.component';
import { ConfirmDialogData } from '../../shared/components/confirm-dialog/confirm-dialog.component';
import { ConfirmationService } from '../../shared/components/confirm-dialog/confirmation.service';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { CreateFabComponent } from '../../shared/components/create-fab/create-fab.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge/status-badge.component';
import {
  AccessRight,
  CampusDto,
  CampusesClient,
  CampusKind,
  CampusLocationsDto,
  ModuleCode,
} from '../../web-api-client';

/**
 * The school's campuses, for its administrators (the Campuses module), as a table. A row opens the campus's details in a
 * dialog; the icons edit it or delete it. Adding and editing a campus have their own page (`CampusPageComponent`). The main
 * campus is the school's registration campus: it cannot be deleted. The code prefix is set under Customization, Campus codes.
 */
@Component({
  selector: 'app-campuses-page',
  imports: [
    HasRightDirective,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    PageHeaderComponent,
    EmptyStateComponent,
    StatusBadgeComponent,
    CreateFabComponent,
    AppIconComponent,
    DataTableComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './campuses.page.html',
  styleUrl: './campuses.page.css',
})
export class CampusesPage {
  private readonly campusesClient = inject(CampusesClient);
  private readonly toast = inject(ToastService);
  private readonly dialog = inject(MatDialog);
  private readonly confirmation = inject(ConfirmationService);
  private readonly campusScope = inject(CampusScopeService);
  private readonly router = inject(Router);

  protected readonly campusModule = ModuleCode.Campus;
  protected readonly rightCreate = AccessRight.Create;
  protected readonly rightEdit = AccessRight.Edit;
  protected readonly rightDelete = AccessRight.Delete;

  protected readonly campuses = signal<readonly CampusDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly busy = signal(false);

  /** The states and cities of the school's country, or null while they load. */
  protected readonly locations = signal<CampusLocationsDto | null>(null);

  protected readonly kinds = CampusKind;

  /** The campuses to list: the campus chosen in the top bar narrows them. */
  readonly visibleCampuses = computed(() => (this.campuses() ?? []).filter((campus) => this.campusScope.shows(campus.id)));

  /** The cell templates the table draws for the name, the type and the actions. */
  private readonly nameCell = viewChild.required<TemplateRef<DataTableCellContext<CampusDto>>>('nameCell');
  private readonly kindCell = viewChild.required<TemplateRef<DataTableCellContext<CampusDto>>>('kindCell');
  private readonly actionsCell = viewChild.required<TemplateRef<DataTableCellContext<CampusDto>>>('actionsCell');

  protected readonly columns = computed<DataTableColumn<CampusDto>[]>(() => [
    {
      key: 'name',
      header: $localize`:@@campuses.colCampus:Campus`,
      valueFn: (c) => `${c.name} ${c.displayCode}`,
      cell: this.nameCell(),
    },
    { key: 'address', header: $localize`:@@campuses.addressColumn:Address`, valueFn: (c) => c.details.address ?? '' },
    { key: 'state', filter: true, header: $localize`:@@campuses.state:State or province`, valueFn: (c) => c.details.stateName ?? '' },
    { key: 'city', filter: true, header: $localize`:@@campuses.city:City`, valueFn: (c) => c.details.cityName ?? '' },
    { key: 'principal', header: $localize`:@@campuses.principal:Principal`, valueFn: (c) => c.details.principalName ?? '' },
    { key: 'phone', header: $localize`:@@campuses.phones:Phone numbers`, valueFn: (c) => c.details.phones.join(' · ') },
    { key: 'kind', filter: true, header: $localize`:@@campuses.colType:Type`, valueFn: (c) => (c.kind === CampusKind.Main ? $localize`:@@campuses.main:Main campus` : $localize`:@@campuses.other:Campus`), cell: this.kindCell() },
    { key: 'actions', header: $localize`:@@common.actions:Actions`, sortable: false, align: 'right', cell: this.actionsCell() },
  ]);

  constructor() {
    this.load();
    this.loadLocations();
  }

  protected load(): void {
    this.loadError.set(null);
    this.campuses.set(null);
    this.campusesClient.getCampuses().subscribe({
      next: (campuses) => this.campuses.set(campuses),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  protected loadLocations(): void {
    this.campusesClient.getCampusLocations().subscribe({
      next: (locations) => this.locations.set(locations),
      error: () => this.locations.set(new CampusLocationsDto({ countryName: undefined, states: [] })),
    });
  }

  /** Opens the campus's details in a dialog. */
  protected openDetails(campus: CampusDto): void {
    this.dialog.open(CampusDetailsDialogComponent, { data: campus, width: '640px', autoFocus: 'dialog' });
  }

  /** Adding a campus has its own page. */
  protected addCampus(): void {
    void this.router.navigate(['/campuses', 'new']);
  }

  /** Editing a campus has its own page too. */
  protected editCampus(campus: CampusDto): void {
    void this.router.navigate(['/campuses', campus.id, 'edit']);
  }

  /** Asks first: a deleted campus disappears for everyone; its data is kept. */
  protected confirmDelete(campus: CampusDto): void {
    const data: ConfirmDialogData = {
      kind: 'delete',
      title: $localize`:@@campuses.deleteTitle:Delete this campus?`,
      item: campus.name,
      message: $localize`:@@campuses.deleteMessage:The campus disappears from the school. Its data is kept. A campus with module grants must have them turned off first.`,
      confirmLabel: $localize`:@@campuses.delete:Delete`,
    };
    this.confirmation.ask(data).subscribe((confirmed) => {
      if (confirmed === true) {
        this.run(this.campusesClient.deleteCampus(campus.id), $localize`:@@campuses.deleted:Campus deleted.`);
      }
    });
  }

  private run(request: Observable<unknown>, done: string): void {
    this.busy.set(true);
    request.subscribe({
      next: () => {
        this.busy.set(false);
        this.toast.success(done);
        this.load();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.toast.error(error);
      },
    });
  }

  protected viewCampusAria(name: string): string {
    return $localize`:@@campuses.viewCampus:View ${name}:INTERPOLATION:`;
  }

  protected editCampusAria(name: string): string {
    return $localize`:@@campuses.editCampus:Edit ${name}:INTERPOLATION:`;
  }

  protected deleteCampusAria(name: string): string {
    return $localize`:@@campuses.deleteCampus:Delete ${name}:INTERPOLATION:`;
  }
}
