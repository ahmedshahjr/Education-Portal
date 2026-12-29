import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal, TemplateRef, viewChild } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { forkJoin, Observable, of } from 'rxjs';
import { CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { loadCampusOptions } from '../../shared/components/campus-filter/load-campus-options';
import { ConfirmDialogComponent, ConfirmDialogData } from '../../shared/components/confirm-dialog/confirm-dialog.component';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { ToastService } from '../../shared/services/toast.service';
import { CampusesClient, HostelBedAllocationDto, HostelBedEndReason, HostelBuildingDto, HostelClient, HostelRoomDto, HostelWardenDto, SchoolGenderPolicy, StudentsClient } from '../../web-api-client';
import { dateKey, fromApiDate } from '../academic-calendar/academic-calendar.logic';
import { moneyText } from '../../shared/regional/money-text';
import { HostelBedData, HostelBedDialog, HostelStudentOption } from './hostel-bed.dialog';
import { HostelFormData, HostelFormDialog } from './hostel-form.dialog';
import { HostelRollCallComponent } from './hostel-roll-call.component';
import { HostelWardenData, HostelWardenDialog } from './hostel-warden.dialog';
import { GENDER_POLICIES, genderPolicyText } from './hostel.logic';

/** A room row with the number of beds in use, counted from its open allocations. */
export interface HostelRoomRow {
  readonly id: string;
  readonly roomNumber: string;
  readonly bedCapacity: number;
  readonly monthlyRate: number | null;
  readonly currencyCode: string | undefined;
  readonly currencyDecimals: number;
  readonly occupied: number;
}

/** The status of a bed in the boarders list: active, transferred, checked out, or ended before the reason was recorded. */
export function bedStatusText(bed: Pick<HostelBedRow, 'endedOn' | 'endReason'>): string {
  if (bed.endedOn === null) {
    return $localize`:@@hostel.status.active:Active`;
  }
  switch (bed.endReason) {
    case HostelBedEndReason.Transferred:
      return $localize`:@@hostel.status.transferred:Transferred`;
    case HostelBedEndReason.CheckedOut:
      return $localize`:@@hostel.status.checkedOut:Checked out`;
    default:
      return $localize`:@@hostel.status.ended:Ended`;
  }
}

/** An open bed of the picked room, with the student's name. */
export interface HostelBedRow {
  readonly id: string;
  readonly studentId: string;
  readonly studentName: string;
  readonly startedOn: string;
  /** Null while the bed is open; the day it ended otherwise. */
  readonly endedOn: string | null;
  /** Why the bed ended. Null while open, and for beds that ended before the reason was recorded. */
  readonly endReason: string | null;
}

/**
 * The hostel screen (EDP-72): the buildings of a campus, and the rooms of the building picked in the list. A building or room is
 * added, edited or deleted in a dialog. The server refuses a delete while a room has ever had a boarder, and checks every rule again.
 */
@Component({
  selector: 'app-hostel-page',
  imports: [MatButtonModule, MatCardModule, MatFormFieldModule, MatSelectModule, DataTableComponent, EmptyStateComponent, HostelRollCallComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './hostel.page.html',
  styleUrl: './hostel.page.css',
})
export class HostelPage implements OnInit {
  private readonly hostel = inject(HostelClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly dialog = inject(MatDialog);
  private readonly toast = inject(ToastService);
  private readonly students = inject(StudentsClient);

  readonly campuses = signal<readonly CampusOption[]>([]);
  readonly campusId = signal<string | null>(null);
  readonly buildings = signal<readonly HostelBuildingDto[]>([]);
  readonly buildingId = signal<string | null>(null);
  readonly rooms = signal<readonly HostelRoomRow[]>([]);
  readonly loading = signal(false);
  readonly roomId = signal<string | null>(null);
  readonly beds = signal<readonly HostelBedRow[]>([]);
  readonly wardens = signal<readonly HostelWardenDto[]>([]);
  /** The names of each building's wardens, keyed by building id, for the buildings list. */
  readonly wardenNames = signal<Readonly<Record<string, string>>>({});
  /** The gender policy the buildings list shows, or 'all'. */
  readonly policyFilter = signal<SchoolGenderPolicy | 'all'>('all');
  /** The occupancy the rooms list shows. */
  readonly occupancyFilter = signal<'all' | 'free' | 'full'>('all');
  readonly policyOptions = GENDER_POLICIES;
  readonly policyText = genderPolicyText;
  readonly studentOptions = signal<readonly HostelStudentOption[]>([]);
  readonly loadError = signal<string | null>(null);

  /** The building the room list shows, or null when none is picked. */
  /** The buildings after the gender policy filter. */
  readonly visibleBuildings = computed(() => {
    const policy = this.policyFilter();
    return policy === 'all' ? this.buildings() : this.buildings().filter((building) => building.genderPolicy === policy);
  });

  /** The rooms after the occupancy filter: rooms with a free bed, or full ones. */
  readonly visibleRooms = computed(() => {
    const filter = this.occupancyFilter();
    if (filter === 'all') {
      return this.rooms();
    }
    return this.rooms().filter((room) => (filter === 'free' ? room.occupied < room.bedCapacity : room.occupied >= room.bedCapacity));
  });

  readonly selectedBuilding = computed(() => this.buildings().find((building) => building.id === this.buildingId()) ?? null);

  private readonly buildingActions = viewChild.required<TemplateRef<DataTableCellContext<HostelBuildingDto>>>('buildingActions');
  private readonly roomActions = viewChild.required<TemplateRef<DataTableCellContext<HostelRoomRow>>>('roomActions');

  /** Column definitions; the action cells are templates of this page, so the columns are set once the view exists. */
  buildingColumns: DataTableColumn<HostelBuildingDto>[] = [];
  roomColumns: DataTableColumn<HostelRoomRow>[] = [];
  bedColumns: DataTableColumn<HostelBedRow>[] = [];
  wardenColumns: DataTableColumn<HostelWardenDto>[] = [
    { key: 'warden', header: $localize`:@@hostel.column.warden:Warden`, valueFn: (w) => w.name, sortable: true },
  ];
  private readonly bedActions = viewChild.required<TemplateRef<DataTableCellContext<HostelBedRow>>>('bedActions');

  ngOnInit(): void {
    this.buildingColumns = [
      { key: 'name', header: $localize`:@@hostel.column.building:Building`, valueFn: (b) => b.name, sortable: true },
      { key: 'policy', header: $localize`:@@hostel.column.genderPolicy:Gender policy`, valueFn: (b) => genderPolicyText(b.genderPolicy) },
      { key: 'mealRate', header: $localize`:@@hostel.column.mealRate:Monthly meal rate`, valueFn: (b) => (b.monthlyMessRate == null ? '' : moneyText(b.monthlyMessRate, b.currencyCode, b.currencyDecimals)), align: 'right' },
      { key: 'wardens', header: $localize`:@@hostel.column.wardens:Wardens`, valueFn: (b) => this.wardenNames()[b.id] ?? '' },
      { key: 'actions', header: '', cell: this.buildingActions() },
    ];
    this.roomColumns = [
      { key: 'room', header: $localize`:@@hostel.column.room:Room`, valueFn: (r) => r.roomNumber, sortable: true },
      { key: 'capacity', header: $localize`:@@hostel.column.capacity:Beds`, valueFn: (r) => r.bedCapacity, align: 'right' },
      { key: 'occupancy', header: $localize`:@@hostel.column.occupancy:Occupancy`, valueFn: (r) => `${r.occupied} / ${r.bedCapacity}` },
      { key: 'rate', header: $localize`:@@hostel.column.monthlyRate:Monthly rate`, valueFn: (r) => (r.monthlyRate === null ? '' : moneyText(r.monthlyRate, r.currencyCode, r.currencyDecimals)), align: 'right' },
      { key: 'actions', header: '', cell: this.roomActions() },
    ];
    this.bedColumns = [
      { key: 'student', header: $localize`:@@hostel.column.student:Student`, valueFn: (b) => b.studentName, sortable: true },
      { key: 'since', header: $localize`:@@hostel.column.since:Since`, valueFn: (b) => b.startedOn },
      { key: 'until', header: $localize`:@@hostel.column.endedOn:Ended on`, valueFn: (b) => b.endedOn ?? '' },
      { key: 'status', header: $localize`:@@hostel.column.status:Status`, valueFn: (b) => bedStatusText(b) },
      { key: 'actions', header: '', cell: this.bedActions() },
    ];
  }

  constructor() {
    loadCampusOptions(this.campusesClient, this.campuses, (id) => this.selectCampus(id));
  }

  selectCampus(id: string): void {
    this.campusId.set(id);
    this.buildingId.set(null);
    this.rooms.set([]);
    this.roomId.set(null);
    this.beds.set([]);
    this.loadBuildings();
    this.loadStudents(id);
  }

  /** Picks a room of the list: its open beds are shown below. */
  selectRoom(id: string): void {
    this.roomId.set(id);
    this.loadBeds();
  }

  openBedDialog(mode: 'allocate' | 'transfer', studentId: string | null): void {
    const campusId = this.campusId();
    if (campusId === null) {
      return;
    }
    const data: HostelBedData = {
      mode,
      rooms: this.rooms(),
      currentRoomId: this.roomId(),
      students: this.studentOptions(),
      studentId,
    };
    this.dialog
      .open(HostelBedDialog, { data, autoFocus: 'first-tabbable', width: '520px' })
      .afterClosed()
      .subscribe((saved: boolean | undefined) => {
        if (saved) {
          this.loadRooms();
          this.loadBeds();
        }
      });
  }

  selectBuilding(id: string | null): void {
    this.buildingId.set(id);
    this.loadRooms();
    this.loadWardens();
  }

  /** Opens the form that names a warden of the picked building; the list reloads when one is named. */
  openWardenDialog(): void {
    const campusId = this.campusId();
    const buildingId = this.buildingId();
    if (campusId === null || buildingId === null) {
      return;
    }
    const data: HostelWardenData = { buildingId, campusId };
    this.dialog
      .open(HostelWardenDialog, { data, autoFocus: 'first-tabbable', width: '520px' })
      .afterClosed()
      .subscribe((saved: boolean | undefined) => {
        if (saved) {
          this.loadWardens();
        }
      });
  }

  /** Fills the warden names of every listed building, so the buildings list shows them. */
  private loadWardenNames(buildingIds: readonly string[]): void {
    if (buildingIds.length === 0) {
      this.wardenNames.set({});
      return;
    }
    forkJoin(buildingIds.map((id) => this.hostel.getWardens(undefined, id))).subscribe({
      next: (lists) => {
        const names: Record<string, string> = {};
        buildingIds.forEach((id, index) => {
          names[id] = lists[index].map((warden) => warden.name).join(', ');
        });
        this.wardenNames.set(names);
      },
      error: (error: unknown) => this.toast.error(error),
    });
  }

  private loadWardens(): void {
    const buildingId = this.buildingId();
    if (buildingId === null) {
      this.wardens.set([]);
      return;
    }
    this.hostel.getWardens(undefined, buildingId).subscribe({
      next: (wardens) => {
        this.wardens.set(wardens);
        this.wardenNames.update((names) => ({ ...names, [buildingId]: wardens.map((warden) => warden.name).join(', ') }));
      },
      error: (error: unknown) => this.toast.error(error),
    });
  }

  openBuildingForm(building: HostelBuildingDto | null): void {
    this.openForm({ kind: 'building', campusId: this.campusId(), buildingId: null, building, room: null });
  }

  openRoomForm(room: HostelRoomRow | null): void {
    this.openForm({ kind: 'room', campusId: this.campusId(), buildingId: this.buildingId(), building: null, room });
  }

  deleteBuilding(building: HostelBuildingDto): void {
    this.confirm(
      $localize`:@@hostel.deleteBuilding.title:Delete building?`,
      $localize`:@@hostel.deleteBuilding.message:The building and its rooms are removed. This is refused if any room has ever had a boarder.`,
      () => this.hostel.deleteBuilding(undefined, building.id),
      () => {
        this.buildingId.set(null);
        this.rooms.set([]);
        this.loadBuildings();
      },
    );
  }

  deleteRoom(room: HostelRoomRow): void {
    this.confirm(
      $localize`:@@hostel.deleteRoom.title:Delete room?`,
      $localize`:@@hostel.deleteRoom.message:This is refused if the room has ever had a boarder.`,
      () => this.hostel.deleteRoom(undefined, room.id),
      () => this.loadRooms(),
    );
  }

  private openForm(data: HostelFormData): void {
    this.dialog
      .open(HostelFormDialog, { data, autoFocus: 'first-tabbable', width: '520px' })
      .afterClosed()
      .subscribe((saved: boolean | undefined) => {
        if (saved) {
          this.loadBuildings();
          this.loadRooms();
        }
      });
  }

  private confirm(title: string, message: string, run: () => Observable<unknown>, done: () => void): void {
    const data: ConfirmDialogData = { title, message, confirmLabel: $localize`:@@hostel.delete.confirm:Delete` };
    this.dialog
      .open(ConfirmDialogComponent, { data, autoFocus: 'dialog' })
      .afterClosed()
      .subscribe((confirmed: boolean | undefined) => {
        if (confirmed === true) {
          run().subscribe({
            next: () => done(),
            error: (error: unknown) => this.toast.error(error),
          });
        }
      });
  }

  private loadStudents(campusId: string): void {
    this.students.getDirectory(undefined, campusId, undefined, undefined, undefined, undefined, undefined).subscribe({
      next: (students) =>
        this.studentOptions.set(students.map((student) => ({ id: student.id, name: `${student.firstName} ${student.lastName}` }))),
      error: (error: unknown) => this.toast.error(error),
    });
  }

  /** Loads the open beds of the picked room, with the student names from the campus directory. */
  private loadBeds(): void {
    const roomId = this.roomId();
    if (roomId === null) {
      this.beds.set([]);
      return;
    }
    this.hostel.getAllocations(undefined, roomId).subscribe({
      next: (allocations: HostelBedAllocationDto[]) => {
        this.beds.set(
          allocations
            .map((allocation) => ({
              id: allocation.id,
              studentId: allocation.studentId,
              studentName: this.studentOptions().find((option) => option.id === allocation.studentId)?.name ?? '',
              startedOn: dateKey(fromApiDate(allocation.startedOn)),
              endedOn: allocation.endedOn ? dateKey(fromApiDate(allocation.endedOn)) : null,
              // The client types the nullable enum as a wrapper class, but the JSON value is the enum name (a string).
              endReason: (allocation.endReason as unknown as string | null | undefined) ?? null,
            })),
        );
      },
      error: (error: unknown) => this.toast.error(error),
    });
  }

  private loadBuildings(): void {
    const campusId = this.campusId();
    if (campusId === null) {
      return;
    }
    this.loading.set(true);
    this.loadError.set(null);
    this.hostel.getBuildings(undefined, campusId).subscribe({
      next: (buildings) => {
        this.buildings.set(buildings);
        this.loading.set(false);
        this.loadWardenNames(buildings.map((building) => building.id));
      },
      error: (error: unknown) => {
        this.loading.set(false);
        this.loadError.set(String(error));
        this.toast.error(error);
      },
    });
  }

  /** Loads the rooms of the picked building and counts the open beds of each, one request per room. */
  private loadRooms(): void {
    const buildingId = this.buildingId();
    if (buildingId === null) {
      this.rooms.set([]);
      return;
    }
    this.hostel.getRooms(undefined, buildingId).subscribe({
      next: (rooms) => {
        const counts = rooms.length === 0
          ? of<HostelBedAllocationDto[][]>([])
          : forkJoin(rooms.map((room) => this.hostel.getAllocations(undefined, room.id)));
        counts.subscribe((allocationsByRoom) => {
          const rows: HostelRoomRow[] = rooms.map((room, index) => ({
            id: room.id,
            roomNumber: room.roomNumber,
            bedCapacity: room.bedCapacity,
            monthlyRate: room.monthlyRate ?? null,
            currencyCode: room.currencyCode,
            currencyDecimals: room.currencyDecimals,
            occupied: (allocationsByRoom[index] ?? []).filter((allocation) => !allocation.endedOn).length,
          }));
          this.rooms.set(rows);
        });
      },
      error: (error: unknown) => this.toast.error(error),
    });
  }
}
