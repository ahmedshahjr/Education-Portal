import { VehicleFormPage } from './vehicle-form.page';
import { ChangeDetectionStrategy, Component, computed, inject, signal, TemplateRef, viewChild } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { loadCampusOptions } from '../../shared/components/campus-filter/load-campus-options';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { ConfirmationService } from '../../shared/components/confirm-dialog/confirmation.service';
import { AppIconComponent } from '../../shared/components/app-icon/app-icon.component';
import { FORM_DIALOG, SIDE_DRAWER_DIALOG } from '../../shared/components/entity-form/form-dialog.component';
import { RightsService } from '../../core/rights/rights.service';
import { ToastService } from '../../shared/services/toast.service';
import { AccessRight, AllocationState, CampusesClient, ClassLevel, ModuleCode, TransportAllocationDto, TransportClient, TransportRouteDto, VehicleDto } from '../../web-api-client';
import { moneyText } from '../../shared/regional/money-text';
import { classLevelLabel } from '../school-page/school-page.labels';
import { TransportFormData, TransportFormDialog } from './transport-form.dialog';
import { calendarDateText, conductorStatusText, deleteVehicleQuestion, driverStatusText, seatStateText, TransportFormKind } from './transport.logic';

/**
 * The transport screen (EDP-71): the vehicles and the routes of a campus, with the forms the server supports. A route is chosen in
 * the route picker, then a stop, a vehicle or a delay is added to it. The server checks every rule again.
 */
@Component({
  selector: 'app-transport-page',
  imports: [MatButtonModule, MatCardModule, MatFormFieldModule, MatSelectModule, RouterLink, AppIconComponent, DataTableComponent, EmptyStateComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './transport.page.html',
  styleUrl: './transport.page.css',
})
export class TransportPage {
  private readonly transport = inject(TransportClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly dialog = inject(MatDialog);
  private readonly confirmation = inject(ConfirmationService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);

  private readonly rights = inject(RightsService);
  /** What the user may do with vehicles; the server checks it again. */
  protected readonly canAdd = computed(() => this.rights.can(ModuleCode.Transport, AccessRight.Create));
  protected readonly canEdit = computed(() => this.rights.can(ModuleCode.Transport, AccessRight.Edit));
  protected readonly canDelete = computed(() => this.rights.can(ModuleCode.Transport, AccessRight.Delete));

  readonly campuses = signal<readonly CampusOption[]>([]);
  readonly campusId = signal<string | null>(null);
  readonly vehicles = signal<readonly VehicleDto[]>([]);
  readonly routes = signal<readonly TransportRouteDto[]>([]);
  readonly routeId = signal<string | null>(null);
  readonly loadError = signal<string | null>(null);
  readonly loading = signal(false);

  /** The student seats list and its vehicle filter (EDP-71). */
  readonly seats = signal<readonly TransportAllocationDto[]>([]);
  readonly seatVehicleFilter = signal<string | null>(null);

  /** The route the stop, vehicle and delay forms act on, or null when none is chosen. */
  readonly selectedRoute = computed(() => this.routes().find((route) => route.id === this.routeId()) ?? null);

  /** The edit and delete buttons of a vehicle row. Its template is read after the view is created, so the vehicle columns are computed. */
  private readonly vehicleActionsCell = viewChild<TemplateRef<DataTableCellContext<VehicleDto>>>('vehicleActionsCell');

  readonly vehicleColumns = computed<DataTableColumn<VehicleDto>[]>(() => [
    { key: 'plate', header: $localize`:@@transport.column.plate:Plate number`, valueFn: (v) => v.plateNumber, sortable: true },
    { key: 'seats', header: $localize`:@@transport.column.seatsTaken:Assigned / Total`, valueFn: (v) => `${v.seatsTaken} / ${v.seatCapacity}`, align: 'right' },
    { key: 'fitness', header: $localize`:@@transport.column.fitness:Fitness expiry`, valueFn: (v) => calendarDateText(v.fitnessExpiry) },
    { key: 'insurance', header: $localize`:@@transport.column.insurance:Insurance expiry`, valueFn: (v) => calendarDateText(v.insuranceExpiry) },
    { key: 'routes', header: $localize`:@@transport.column.vehicleRoutes:Routes`, valueFn: (v) => v.routeNames ?? '' },
    { key: 'driverName', header: $localize`:@@transport.column.driverName:Driver`, valueFn: (v) => v.driverName ?? '' },
    { key: 'driver', filter: true, header: $localize`:@@transport.column.driver:Driver clearance`, valueFn: (v) => driverStatusText(v.driverStatus) },
    { key: 'conductor', filter: true, header: $localize`:@@transport.column.conductor:Conductor clearance`, valueFn: (v) => conductorStatusText(v.conductorStatus) },
    { key: 'actions', header: $localize`:@@transport.column.actions:Actions`, valueFn: () => null, sortable: false, align: 'right', cell: this.vehicleActionsCell() },
  ]);

  readonly seatColumns: DataTableColumn<TransportAllocationDto>[] = [
    { key: 'student', header: $localize`:@@transport.column.student:Student`, valueFn: (s) => s.studentName, sortable: true },
    { key: 'class', filter: true, header: $localize`:@@transport.column.class:Class / section`, valueFn: (s) => (s.level ? [classLevelLabel(s.level as unknown as ClassLevel), s.sectionName].filter(Boolean).join(' / ') : '') },
    { key: 'seatRoute', filter: true, header: $localize`:@@transport.column.seatRoute:Route`, valueFn: (s) => s.routeName },
    { key: 'seatStop', filter: true, header: $localize`:@@transport.column.stop:Stop`, valueFn: (s) => s.stopName },
    { key: 'fee', header: $localize`:@@transport.column.monthlyFee:Monthly fee`, valueFn: (s) => moneyText(s.monthlyFee, s.currencyCode, s.currencyDecimals), align: 'right' },
    { key: 'seatStatus', filter: true, header: $localize`:@@transport.column.seatStatus:Status`, valueFn: (s) => seatStateText(s.isActive) },
    { key: 'started', header: $localize`:@@transport.column.started:Started`, valueFn: (s) => calendarDateText(s.startedOn) },
  ];

  readonly routeColumns: DataTableColumn<TransportRouteDto>[] = [
    { key: 'name', header: $localize`:@@transport.column.routeName:Route`, valueFn: (r) => r.name, sortable: true },
    { key: 'stops', header: $localize`:@@transport.column.stopCount:Stops`, valueFn: (r) => r.stopCount, align: 'right' },
    {
      key: 'approval', filter: true,
      header: $localize`:@@transport.column.approval:Approval`,
      valueFn: (r) => (r.pendingApproval ? $localize`:@@transport.approval.waiting:Waiting for approval` : ''),
    },
  ];

  constructor() {
    loadCampusOptions(this.campusesClient, this.campuses, (id) => this.selectCampus(id), inject(ActivatedRoute).snapshot.queryParamMap.get('campusId'));
  }

  selectCampus(id: string): void {
    this.campusId.set(id);
    this.routeId.set(null);
    this.load();
  }

  /** Opens one route's detail page (its stops). */
  openRoute(route: TransportRouteDto): void {
    void this.router.navigate(['/transport', 'routes', route.id]);
  }

  selectRoute(id: string | null): void {
    this.routeId.set(id);
  }

  /** Opens one form as a dialog: every form the server supports fits one (ADR-024, see `isDialogForm`). */
  openForm(kind: TransportFormKind): void {
    const data: TransportFormData = {
      kind,
      campuses: this.campuses(),
      campusId: this.campusId(),
      routeId: this.routeId(),
      routes: this.routes(),
      vehicles: this.vehicles(),
    };
    this.dialog
      .open(TransportFormDialog, { ...FORM_DIALOG, data })
      .afterClosed()
      .subscribe((saved: boolean | undefined) => {
        if (saved) {
          this.load();
        }
      });
  }

  protected editLabel(vehicle: VehicleDto): string {
    return $localize`:@@transport.editVehicleLabel:Edit ${vehicle.plateNumber}:plate:`;
  }

  protected deleteLabel(vehicle: VehicleDto): string {
    return $localize`:@@transport.deleteVehicleLabel:Delete ${vehicle.plateNumber}:plate:`;
  }

  /** Asks first, then deletes a vehicle. The server refuses a vehicle that is on a route. */
  confirmRemove(vehicle: VehicleDto): void {
    this.confirmation.ask(deleteVehicleQuestion(vehicle.plateNumber)).subscribe((confirmed) => {
      if (confirmed) {
        this.transport.deleteVehicle(undefined, vehicle.id).subscribe({
          next: () => {
            this.toast.success($localize`:@@transport.vehicleRemoved:The vehicle is deleted.`);
            this.load();
          },
          error: (error: unknown) => this.toast.error(error),
        });
      }
    });
  }

  selectSeatVehicle(vehicleId: string | null): void {
    this.seatVehicleFilter.set(vehicleId);
    this.loadSeats();
  }

  /** Loads the student seats of the campus running and ended (EDP-71). */
  private loadSeats(): void {
    const campusId = this.campusId();
    if (campusId === null) {
      return;
    }
    this.transport
      .getAllocations2(undefined, campusId, undefined, this.seatVehicleFilter() ?? undefined, AllocationState.All)
      .subscribe({
        next: (seats) => this.seats.set(seats),
        error: (error: unknown) => this.toast.error(error),
      });
  }

  private load(): void {
    const campusId = this.campusId();
    if (campusId === null) {
      return;
    }
    this.loading.set(true);
    this.loadError.set(null);
    forkJoin({
      vehicles: this.transport.getVehicles(undefined, campusId),
      routes: this.transport.getRoutes(undefined, campusId),
    }).subscribe({
      next: ({ vehicles, routes }) => {
        this.vehicles.set(vehicles);
        this.routes.set(routes);
        this.loading.set(false);
        this.loadSeats();
      },
      error: (error: unknown) => {
        this.loading.set(false);
        this.loadError.set(String(error));
        this.toast.error(error);
      },
    });
  }

  protected openVehicleForm(event: MouseEvent, vehicleId?: string): void {
    if (event.ctrlKey || event.metaKey || event.shiftKey || event.button !== 0) {
      return;
    }
    event.preventDefault();
    this.dialog
      .open<VehicleFormPage, { vehicleId?: string; campusId?: string | null }, boolean>(VehicleFormPage, {
        ...SIDE_DRAWER_DIALOG,
        data: { vehicleId, campusId: this.campusId() },
      })
      .afterClosed()
      .subscribe((saved) => {
        if (saved) {
          this.load();
        }
      });
  }
}
