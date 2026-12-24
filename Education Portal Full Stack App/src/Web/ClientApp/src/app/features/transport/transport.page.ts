import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { Router } from '@angular/router';
import { forkJoin } from 'rxjs';
import { CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { loadCampusOptions } from '../../shared/components/campus-filter/load-campus-options';
import { DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { ToastService } from '../../shared/services/toast.service';
import { CampusesClient, TransportClient, TransportRouteDto, VehicleDto } from '../../web-api-client';
import { TransportDriverData, TransportDriverDialog } from './transport-driver.dialog';
import { TransportFormData, TransportFormDialog } from './transport-form.dialog';
import { calendarDateText, conductorStatusText, driverStatusText, TransportFormKind } from './transport.logic';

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

  /** The route the stop, vehicle and delay forms act on, or null when none is chosen. */
  readonly selectedRoute = computed(() => this.routes().find((route) => route.id === this.routeId()) ?? null);

  readonly vehicleColumns: DataTableColumn<VehicleDto>[] = [
    { key: 'plate', header: $localize`:@@transport.column.plate:Plate number`, valueFn: (v) => v.plateNumber, sortable: true },
    { key: 'seats', header: $localize`:@@transport.column.seats:Seats`, valueFn: (v) => v.seatCapacity, align: 'right' },
    { key: 'fitness', header: $localize`:@@transport.column.fitness:Fitness expiry`, valueFn: (v) => calendarDateText(v.fitnessExpiry) },
    { key: 'insurance', header: $localize`:@@transport.column.insurance:Insurance expiry`, valueFn: (v) => calendarDateText(v.insuranceExpiry) },
    { key: 'driver', header: $localize`:@@transport.column.driver:Driver clearance`, valueFn: (v) => driverStatusText(v.driverStatus) },
    { key: 'conductor', header: $localize`:@@transport.column.conductor:Conductor clearance`, valueFn: (v) => conductorStatusText(v.conductorStatus) },
  ];

  readonly routeColumns: DataTableColumn<TransportRouteDto>[] = [
    { key: 'name', header: $localize`:@@transport.column.routeName:Route`, valueFn: (r) => r.name, sortable: true },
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
      },
      error: (error: unknown) => {
        this.loading.set(false);
        this.loadError.set(String(error));
        this.toast.error(error);
      },
    });
  }
}
