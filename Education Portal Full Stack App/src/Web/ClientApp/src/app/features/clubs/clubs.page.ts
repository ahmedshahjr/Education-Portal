import { ChangeDetectionStrategy, Component, computed, inject, signal, TemplateRef, viewChild } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatCardModule } from '@angular/material/card';
import { Router, RouterLink } from '@angular/router';
import { SIDE_DRAWER_DIALOG } from '../../shared/components/entity-form/form-dialog.component';
import { ClubFormPage } from './club-form.page';
import { problemMessages } from '../../core/http/problem-details';
import { MODULE_CODES } from '../../core/modules/modules.service';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { CampusFilterComponent, CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { HasRightDirective } from '../../shared/directives/has-right.directive';
import { ToastService } from '../../shared/services/toast.service';
import { AccessRight, CampusDto, CampusesClient, ClubsClient, IClubDto, SetClubStatusCommand } from '../../web-api-client';
import { clubCategoryLabel } from './clubs.logic';
import { CreateFabComponent } from '../../shared/components/create-fab/create-fab.component';

/** A club as the table shows it, with its campus name for the list. */
interface ClubRow extends IClubDto {
  readonly campusName: string;
}

/**
 * The clubs of the school (Academic setup module, EDP-62): the list, with activation and deactivation. A club is
 * added and edited on its own form page, and its roster, join requests and achievements are on its profile page. The server
 * decides what the user may see and change.
 */
@Component({
  selector: 'app-clubs-page',
  imports: [
    DataTableComponent,
    RouterLink,
    MatButtonModule,
    MatCardModule,
    PageHeaderComponent,
    EmptyStateComponent,
    CampusFilterComponent,
    HasRightDirective,
    CreateFabComponent,],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './clubs.page.html',
})
export class ClubsPage {
  protected readonly fabModule = MODULE_CODES.academicSetup;
  private readonly clubsClient = inject(ClubsClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  private readonly dialog = inject(MatDialog);

  protected readonly moduleSetup = MODULE_CODES.academicSetup;
  protected readonly rightCreate = AccessRight.Create;
  protected readonly rightEdit = AccessRight.Edit;

  protected readonly clubs = signal<readonly ClubRow[] | null>(null);
  protected readonly campuses = signal<readonly CampusDto[]>([]);
  protected readonly loadError = signal<string | null>(null);

  /** The campus of the list (null for all). */
  protected readonly selectedCampusId = signal<string | null>(null);

  protected readonly campusOptions = computed<readonly CampusOption[]>(() =>
    this.campuses().map((campus) => ({ id: campus.id, name: campus.name })),
  );

  protected readonly visibleRows = computed(() => {
    const campusId = this.selectedCampusId();
    return (this.clubs() ?? []).filter((club) => campusId === null || club.campusId === campusId);
  });

  private readonly nameCell = viewChild.required<TemplateRef<DataTableCellContext<ClubRow>>>('nameCell');
  private readonly membersCapacityCell = viewChild.required<TemplateRef<DataTableCellContext<ClubRow>>>('membersCapacityCell');
  private readonly statusCell = viewChild.required<TemplateRef<DataTableCellContext<ClubRow>>>('statusCell');
  private readonly actionsCell = viewChild.required<TemplateRef<DataTableCellContext<ClubRow>>>('actionsCell');

  protected readonly columns = computed<DataTableColumn<ClubRow>[]>(() => [
    { key: 'name', header: $localize`:@@clubs.colName:Club name`, valueFn: (r) => r.name, cell: this.nameCell() },
    { key: 'campus', filter: true, header: $localize`:@@clubs.colCampus:Campus`, valueFn: (r) => r.campusName },
    { key: 'category', filter: true, header: $localize`:@@clubs.colCategory:Category`, valueFn: (r) => clubCategoryLabel(r.category) },
    { key: 'advisor', filter: true, header: $localize`:@@clubs.colAdvisor:Faculty advisor`, valueFn: (r) => r.facultyAdvisorName ?? '' },
    { key: 'membersCapacity', header: $localize`:@@clubs.colMembersCapacity:Members / Capacity`, valueFn: (r) => `${r.members} / ${r.seatCapacity}`, cell: this.membersCapacityCell() },
    { key: 'status', filter: true, header: $localize`:@@clubs.colStatus:Status`, valueFn: (r) => r.isActive ? $localize`:@@clubs.statusActive:Active` : $localize`:@@clubs.statusInactive:Inactive`, cell: this.statusCell() },
    { key: 'actions', header: $localize`:@@common.actions:Actions`, sortable: false, stickyEnd: true, cell: this.actionsCell() },
  ]);

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loadError.set(null);
    this.clubs.set(null);
    this.campusesClient.getCampuses().subscribe({
      next: (campuses) => {
        this.campuses.set(campuses);
        this.loadClubs(campuses);
      },
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  private loadClubs(campuses: readonly CampusDto[]): void {
    const names = new Map(campuses.map((campus) => [campus.id, campus.name]));
    this.clubsClient.getClubs(undefined, undefined, undefined, undefined).subscribe({
      next: (clubs) => this.clubs.set(clubs.map((club) => ({ ...club, campusName: names.get(club.campusId) ?? '' }))),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  /** Opens the club's own page. */
  protected open(club: IClubDto): void {
    void this.router.navigate(['/clubs', club.id]);
  }

  /** Makes a club active or inactive. An inactive club takes no new members and is never deleted. */
  protected toggleStatus(club: ClubRow): void {
    this.clubsClient.setStatus(undefined, club.id, new SetClubStatusCommand({ isActive: !club.isActive })).subscribe({
      next: () => {
        this.toast.success($localize`:@@clubs.statusSaved:Club status saved.`);
        this.load();
      },
      error: (error: unknown) => this.toast.error(problemMessages(error)[0]),
    });
  }

  protected openClubForm(event: MouseEvent, id?: string): void {
    if (event.ctrlKey || event.metaKey || event.shiftKey || event.button !== 0) {
      return;
    }
    event.preventDefault();
    this.dialog
      .open<ClubFormPage, { id?: string; campusId?: string | null }, boolean>(ClubFormPage, {
        ...SIDE_DRAWER_DIALOG,
        data: { id, campusId: this.selectedCampusId() },
      })
      .afterClosed()
      .subscribe((saved) => {
        if (saved) {
          this.load();
        }
      });
  }
}
