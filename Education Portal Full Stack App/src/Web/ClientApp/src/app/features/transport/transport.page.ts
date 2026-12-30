import { ChangeDetectionStrategy, Component, computed, inject, signal, TemplateRef, viewChild } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { Router } from '@angular/router';
import { forkJoin } from 'rxjs';
import { CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { loadCampusOptions } from '../../shared/components/campus-filter/load-campus-options';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { ConfirmDialogComponent, ConfirmDialogData } from '../../shared/components/confirm-dialog/confirm-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import { AllocationState, CampusesClient, ClassLevel, DriverCompliance, TransportAllocationDto, TransportClient, TransportRouteDto, VehicleDto } from '../../web-api-client';
import { moneyText } from '../../shared/regional/money-text';
import { classLevelLabel } from '../school-page/school-page.labels';
import { TransportDriverData, TransportDriverDialog } from './transport-driver.dialog';
import { TransportFormData, TransportFormDialog } from './transport-form.dialog';
import { calendarDateText, conductorStatusText, driverStatusText, seatStateText, TransportFormKind } from './transport.logic';

/**
 * The transport screen (EDP-71): the vehicles and the routes of a campus, with the forms the server supports. A route is chosen in
 * the route picker, then a stop, a vehicle or a delay is added to it. The server checks every rule again.
 */
@Component({
  selector: 'app-transport-page',
  imports: [MatButtonModule, MatCardModule, MatFormFieldModule, MatSelectModule, DataTableComponent, EmptyStateComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './transport.page.html',
  styleUrl: './transport.page.css',
})
export class TransportPage {
  private readonly transport = inject(TransportClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly dialog = inject(MatDialog);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);

  readonly campuses = signal<readonly CampusOption[]>([]);
  readonly campusId = signal<string | null>(null);
  readonly vehicles = signal<readonly VehicleDto[]>([]);
  readonly routes = signal<readonly TransportRouteDto[]>([]);
  readonly routeId = signal<string | null>(null);
  readonly loadError = signal<string | null>(null);
  readonly loading = signal(false);

  /** The compliance filter of the vehicle list; null shows every vehicle (EDP-71). */
  readonly complianceFilter = signal<DriverCompliance | null>(null);
  readonly complianceOptions: readonly { value: DriverCompliance; label: string }[] = [
    { value: DriverCompliance.NoDriver, label: $localize`:@@transport.compliance.noDriver:No driver set` },
    { value: DriverCompliance.Cleared, label: $localize`:@@transport.compliance.cleared:Cleared` },
    { value: DriverCompliance.ExpiringSoon, label: $localize`:@@transport.compliance.expiringSoon:Expiring soon` },
    { value: DriverCompliance.Expired, label: $localize`:@@transport.compliance.expired:Clearance expired` },
  ];
  readonly filteredVehicles = computed(() => {
    const status = this.complianceFilter();
    return status === null ? this.vehicles() : this.vehicles().filter((vehicle) => vehicle.driverStatus === status);
  });

  /** The student seats list and its filters: route, vehicle and state (EDP-71). */
  readonly seats = signal<readonly TransportAllocationDto[]>([]);
  readonly seatRouteFilter = signal<string | null>(null);
  readonly seatVehicleFilter = signal<string | null>(null);
  readonly seatState = signal<AllocationState>(AllocationState.All);
  readonly seatStateOptions: readonly { value: AllocationState; label: string }[] = [
    { value: AllocationState.All, label: $localize`:@@transport.seat.all:All seats` },
    { value: AllocationState.Active, label: $localize`:@@transport.seat.activeOption:Active seats` },
    { value: AllocationState.Ended, label: $localize`:@@transport.seat.endedOption:Ended seats` },
  ];

  /** The route the stop, vehicle and delay forms act on, or null when none is chosen. */
  readonly selectedRoute = computed(() => this.routes().find((route) => route.id === this.routeId()) ?? null);

  /** The delete button of a vehicle row. Its template is read after the view is created, so the vehicle columns are computed. */
  private readonly removeVehicleCell = viewChild<TemplateRef<DataTableCellContext<VehicleDto>>>('removeVehicleCell');

  readonly vehicleColumns = computed<DataTableColumn<VehicleDto>[]>(() => [
    { key: 'plate', header: $localize`:@@transport.column.plate:Plate number`, valueFn: (v) => v.plateNumber, sortable: true },
    { key: 'seats', header: $localize`:@@transport.column.seatsTaken:Assigned / Total`, valueFn: (v) => `${v.seatsTaken} / ${v.seatCapacity}`, align: 'right' },
    { key: 'fitness', header: $localize`:@@transport.column.fitness:Fitness expiry`, valueFn: (v) => calendarDateText(v.fitnessExpiry) },
    { key: 'insurance', header: $localize`:@@transport.column.insurance:Insurance expiry`, valueFn: (v) => calendarDateText(v.insuranceExpiry) },
    { key: 'routes', header: $localize`:@@transport.column.vehicleRoutes:Routes`, valueFn: (v) => v.routeNames ?? '' },
    { key: 'driverName', header: $localize`:@@transport.column.driverName:Driver`, valueFn: (v) => v.driverName ?? '' },
    { key: 'driver', header: $localize`:@@transport.column.driver:Driver clearance`, valueFn: (v) => driverStatusText(v.driverStatus) },
    { key: 'conductor', header: $localize`:@@transport.column.conductor:Conductor clearance`, valueFn: (v) => conductorStatusText(v.conductorStatus) },
    { key: 'actions', header: $localize`:@@transport.column.actions:Actions`, valueFn: () => null, cell: this.removeVehicleCell() },
  ]);

  readonly seatColumns: DataTableColumn<TransportAllocationDto>[] = [
    { key: 'student', header: $localize`:@@transport.column.student:Student`, valueFn: (s) => s.studentName, sortable: true },
    { key: 'class', header: $localize`:@@transport.column.class:Class / section`, valueFn: (s) => (s.level ? [classLevelLabel(s.level as unknown as ClassLevel), s.sectionName].filter(Boolean).join(' / ') : '') },
    { key: 'seatRoute', header: $localize`:@@transport.column.seatRoute:Route`, valueFn: (s) => s.routeName },
    { key: 'seatStop', header: $localize`:@@transport.column.stop:Stop`, valueFn: (s) => s.stopName },
    { key: 'fee', header: $localize`:@@transport.column.monthlyFee:Monthly fee`, valueFn: (s) => moneyText(s.monthlyFee, s.currencyCode, s.currencyDecimals), align: 'right' },
    { key: 'seatStatus', header: $localize`:@@transport.column.seatStatus:Status`, valueFn: (s) => seatStateText(s.isActive) },
    { key: 'started', header: $localize`:@@transport.column.started:Started`, valueFn: (s) => calendarDateText(s.startedOn) },
  ];

  readonly routeColumns: DataTableColumn<TransportRouteDto>[] = [
    { key: 'name', header: $localize`:@@transport.column.routeName:Route`, valueFn: (r) => r.name, sortable: true },
    { key: 'stops', header: $localize`:@@transport.column.stopCount:Stops`, valueFn: (r) => r.stopCount, align: 'right' },
    {
      key: 'approval',
      header: $localize`:@@transport.column.approval:Approval`,
      valueFn: (r) => (r.pendingApproval ? $localize`:@@transport.approval.waiting:Waiting for approval` : ''),
    },
  ];

  constructor() {
    loadCampusOptions(this.campusesClient, this.campuses, (id) => this.selectCampus(id));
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
      .open(TransportFormDialog, { data, autoFocus: 'first-tabbable', width: '520px' })
      .afterClosed()
      .subscribe((saved: boolean | undefined) => {
        if (saved) {
          this.load();
        }
      });
  }

  /** Opens the driver or conductor dialog for the campus's vehicles (EDP-71). */
  openDriverDialog(role: 'driver' | 'conductor' = 'driver'): void {
    const campusId = this.campusId();
    if (campusId === null) {
      return;
    }
    const data: TransportDriverData = { campusId, vehicles: this.vehicles(), role };
    this.dialog
      .open(TransportDriverDialog, { data, autoFocus: 'first-tabbable', width: '520px' })
      .afterClosed()
      .subscribe((saved: boolean | undefined) => {
        if (saved) {
          this.load();
        }
      });
  }

  /** Asks first, then deletes a vehicle. The server refuses a vehicle that is on a route. */
  confirmRemove(vehicle: VehicleDto): void {
    const data: ConfirmDialogData = {
      title: $localize`:@@transport.removeVehicleTitle:Delete the vehicle?`,
      message: $localize`:@@transport.removeVehicleMessage:The vehicle ${vehicle.plateNumber}:plate: is deleted. A vehicle that is on a route cannot be deleted.`,
      confirmLabel: $localize`:@@transport.removeVehicle:Delete`,
    };
    this.dialog
      .open(ConfirmDialogComponent, { data, autoFocus: 'dialog' })
      .afterClosed()
      .subscribe((confirmed: boolean | undefined) => {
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

  /** Changes the compliance filter of the vehicle list. */
  selectCompliance(status: DriverCompliance | null): void {
    this.complianceFilter.set(status);
  }

  selectSeatRoute(routeId: string | null): void {
    this.seatRouteFilter.set(routeId);
    this.loadSeats();
  }

  selectSeatVehicle(vehicleId: string | null): void {
    this.seatVehicleFilter.set(vehicleId);
    this.loadSeats();
  }

  selectSeatState(state: AllocationState): void {
    this.seatState.set(state);
    this.loadSeats();
  }

  /** Loads the student seats of the campus with the current filters (EDP-71). */
  private loadSeats(): void {
    const campusId = this.campusId();
    if (campusId === null) {
      return;
    }
    this.transport
      .getAllocations2(undefined, campusId, this.seatRouteFilter() ?? undefined, this.seatVehicleFilter() ?? undefined, this.seatState())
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
}
