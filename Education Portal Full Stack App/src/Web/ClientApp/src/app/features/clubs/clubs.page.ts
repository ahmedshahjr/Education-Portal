import { ChangeDetectionStrategy, Component, computed, inject, signal, TemplateRef, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { Router, RouterLink } from '@angular/router';
import { Observable } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { CampusFilterComponent, CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { ToastService } from '../../shared/services/toast.service';
import {
  CampusDto,
  CampusesClient,
  ClubCategory,
  ClubsClient,
  CreateClubCommand,
  IClubDto,
  SetClubStatusCommand,
  StaffProfileListItemDto,
  StaffProfilesClient,
  UpdateClubCommand,
} from '../../web-api-client';
import {
  CLUB_CATEGORIES,
  CLUB_DESCRIPTION_MAX_LENGTH,
  CLUB_NAME_MAX_LENGTH,
  CLUB_SCHEDULE_MAX_LENGTH,
  CLUB_SEAT_CAPACITY_MAX,
  CLUB_SEAT_CAPACITY_MIN,
  clubCategoryLabel,
} from './clubs.logic';

/** A club as the table shows it, with its campus name for the list. */
interface ClubRow extends IClubDto {
  readonly campusName: string;
}

/**
 * The clubs of the school (Academic setup module, EDP-62): the list, a form to add or
 * edit a club, and activation and deactivation. A club's roster, join requests and achievements are on its own page. The
 * server decides what the user may see and change; the form mirrors the server's limits so a wrong value is shown before anything
 * is sent.
 */
@Component({
  selector: 'app-clubs-page',
  imports: [
    DataTableComponent,
    RouterLink,
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    PageHeaderComponent,
    EmptyStateComponent,
    CampusFilterComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './clubs.page.html',
  styleUrl: './clubs.page.css',
})
export class ClubsPage {
  private readonly clubsClient = inject(ClubsClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly staffClient = inject(StaffProfilesClient);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);

  protected readonly clubCategories = CLUB_CATEGORIES;
  protected readonly categoryLabel = clubCategoryLabel;
  protected readonly limits = {
    name: CLUB_NAME_MAX_LENGTH,
    description: CLUB_DESCRIPTION_MAX_LENGTH,
    schedule: CLUB_SCHEDULE_MAX_LENGTH,
    seatCapacityMin: CLUB_SEAT_CAPACITY_MIN,
    seatCapacityMax: CLUB_SEAT_CAPACITY_MAX,
  };

  protected readonly clubs = signal<readonly ClubRow[] | null>(null);
  protected readonly campuses = signal<readonly CampusDto[]>([]);
  protected readonly staff = signal<readonly StaffProfileListItemDto[]>([]);
  protected readonly loadError = signal<string | null>(null);

  /** The campus of the list (null for all). */
  protected readonly selectedCampusId = signal<string | null>(null);

  /** The form is open for a new club (editingId null) or for the club being edited. */
  protected readonly adding = signal(false);
  protected readonly editingId = signal<string | null>(null);
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly campusOptions = computed<readonly CampusOption[]>(() =>
    this.campuses().map((campus) => ({ id: campus.id, name: campus.name })),
  );

  protected readonly visibleRows = computed(() => {
    const campusId = this.selectedCampusId();
    return (this.clubs() ?? []).filter((club) => campusId === null || club.campusId === campusId);
  });

  protected readonly form = inject(FormBuilder).group({
    name: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(CLUB_NAME_MAX_LENGTH)]],
    campusId: [null as string | null, Validators.required],
    description: ['', Validators.maxLength(CLUB_DESCRIPTION_MAX_LENGTH)],
    category: [ClubCategory.Other as ClubCategory, Validators.required],
    schedule: ['', Validators.maxLength(CLUB_SCHEDULE_MAX_LENGTH)],
    facultyAdvisorId: [null as string | null],
    seatCapacity: [30 as number | null, [Validators.required, Validators.min(CLUB_SEAT_CAPACITY_MIN), Validators.max(CLUB_SEAT_CAPACITY_MAX)]],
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
    this.form.controls.campusId.valueChanges.pipe(takeUntilDestroyed()).subscribe((campusId) => this.loadStaff(campusId));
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

  /** The staff of a campus, to pick a faculty advisor from. Nothing is loaded until a campus is chosen. */
  private loadStaff(campusId: string | null): void {
    if (campusId === null) {
      this.staff.set([]);
      return;
    }
    this.staffClient.getStaffProfiles(undefined, campusId).subscribe({
      next: (staff) => this.staff.set(staff),
      error: () => this.staff.set([]),
    });
  }

  /** Opens the club's own page. */
  protected open(club: IClubDto): void {
    void this.router.navigate(['/clubs', club.id]);
  }

  protected startAdd(): void {
    this.errors.set([]);
    this.editingId.set(null);
    this.form.controls.campusId.enable();
    this.form.reset({
      name: '',
      campusId: this.selectedCampusId(),
      description: '',
      category: ClubCategory.Other,
      schedule: '',
      facultyAdvisorId: null,
      seatCapacity: 30,
    });
    this.adding.set(true);
  }

  /** Opens the form with a club's details. The campus stays fixed, because a club belongs to one campus. */
  protected startEdit(club: ClubRow): void {
    this.errors.set([]);
    this.editingId.set(club.id);
    this.form.controls.campusId.disable();
    this.form.reset({
      name: club.name,
      campusId: club.campusId,
      description: club.description ?? '',
      category: club.category,
      schedule: club.schedule ?? '',
      facultyAdvisorId: club.facultyAdvisorId ?? null,
      seatCapacity: club.seatCapacity,
    });
    this.loadStaff(club.campusId);
    this.adding.set(true);
  }

  protected cancelAdd(): void {
    this.adding.set(false);
    this.editingId.set(null);
    this.form.controls.campusId.enable();
    this.errors.set([]);
  }

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const value = this.form.getRawValue();
    const id = this.editingId();
    const request: Observable<unknown> =
      id === null
        ? this.clubsClient.createClub(
            undefined,
            new CreateClubCommand({
              campusId: value.campusId!,
              name: value.name.trim(),
              description: value.description.trim() || undefined,
              seatCapacity: value.seatCapacity!,
              category: value.category,
              schedule: value.schedule.trim() || undefined,
              facultyAdvisorId: value.facultyAdvisorId ?? undefined,
            }),
          )
        : this.clubsClient.updateClub(
            undefined,
            id,
            new UpdateClubCommand({
              name: value.name.trim(),
              description: value.description.trim() || undefined,
              seatCapacity: value.seatCapacity!,
              category: value.category,
              schedule: value.schedule.trim() || undefined,
              facultyAdvisorId: value.facultyAdvisorId ?? undefined,
            }),
          );
    this.busy.set(true);
    request.subscribe({
      next: () => {
        this.busy.set(false);
        this.cancelAdd();
        this.toast.success($localize`:@@clubs.saved:Club saved.`);
        this.load();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
      },
    });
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
}
