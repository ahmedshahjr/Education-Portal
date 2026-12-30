import { ChangeDetectionStrategy, Component, computed, inject, input, OnInit, signal, TemplateRef, viewChild } from '@angular/core';
import { MatDialog } from '@angular/material/dialog';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { LocalDatePipe } from '../../core/i18n/local-date.pipe';
import { RouterLink } from '@angular/router';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { ConfirmationService } from '../../shared/components/confirm-dialog/confirmation.service';
import { FORM_DIALOG } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import {
  API_BASE_URL,
  ChangeAuditAction,
  BoardingKind,
  ChangeAuditClient,
  ChangeAuditDto,
  RecordBoardingCommand,
  RouteBoardingDto,
  RouteAllocationDto,
  RouteStopDto,
  TransportClient,
  TransportRouteDetailDto,
  VehicleDto,
} from '../../web-api-client';
import { TransportSeatData, TransportSeatDialog } from './transport-seat.dialog';
import { RouteApprovalComponent } from './route-approval.component';
import { calendarDateText, conductorStatusText, driverStatusText } from './transport.logic';

/** One stop time as `HH:mm`, from the server's `HH:mm:ss`. */
export function pickupTimeText(value: string): string {
  return value.slice(0, 5);
}

/**
 * One transport route with its stops in pickup order (EDP-71). The route comes from the server, which checks the Transport module,
 * the View right and the campus on every request. Another school's route, or an unknown one, shows the same "not found" message.
 */
@Component({
  selector: 'app-transport-route-page',
  imports: [MatButtonModule, MatCardModule, RouterLink, DataTableComponent, EmptyStateComponent, LocalDatePipe, RouteApprovalComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './transport-route.page.html',
  styleUrl: './transport-route.page.css',
})
export class TransportRoutePage implements OnInit {
  private readonly transport = inject(TransportClient);
  private readonly dialog = inject(MatDialog);
  private readonly toast = inject(ToastService);
  private readonly confirmation = inject(ConfirmationService);
  private readonly apiBase = inject(API_BASE_URL);
  private readonly audit = inject(ChangeAuditClient);

  /** The route's public id, from the URL (`/transport/routes/:routeId`). */
  readonly routeId = input.required<string>();

  /** The roster PDF of this route; the server checks the right on every download (EDP-71). */
  get rosterUrl(): string {
    return `${this.apiBase}/api/Transport/routes/${this.routeId()}/roster.pdf`;
  }

  readonly route = signal<TransportRouteDetailDto | null>(null);
  readonly loadError = signal<string | null>(null);
  readonly loading = signal(false);
  /** The vehicle on this route with its driver and conductor clearance state, or null while none is assigned (EDP-71). */
  readonly vehicle = signal<VehicleDto | null>(null);
  protected readonly driverStatusText = driverStatusText;
  protected readonly conductorStatusText = conductorStatusText;
  readonly seats = signal<readonly RouteAllocationDto[]>([]);
  /** Today's logged boardings and drop-offs of this route, oldest first (EDP-71). */
  readonly boardings = signal<readonly RouteBoardingDto[]>([]);
  protected readonly boardingKind = BoardingKind;
  /** The route's own recorded changes, newest first (ADR-016). Null until they load. */
  readonly history = signal<readonly ChangeAuditDto[] | null>(null);

  readonly stopColumns: DataTableColumn<RouteStopDto>[] = [
    { key: 'sequence', header: $localize`:@@transport.route.column.sequence:Order`, valueFn: (s) => s.sequence, align: 'right' },
    { key: 'name', header: $localize`:@@transport.route.column.stop:Stop`, valueFn: (s) => s.name, sortable: true },
    { key: 'pickup', header: $localize`:@@transport.route.column.pickup:Pickup time`, valueFn: (s) => pickupTimeText(s.pickupTime) },
    { key: 'dropOff', header: $localize`:@@transport.route.column.dropOff:Drop-off time`, valueFn: (s) => (s.dropOffTime ? pickupTimeText(s.dropOffTime) : '') },
  ];

  /** The "End seat" button of each passenger row, from the template below. */
  private readonly endSeatCell = viewChild<TemplateRef<DataTableCellContext<RouteAllocationDto>>>('endSeatCell');
  /** The Board and Drop buttons of each passenger row, from the template below. */
  private readonly boardingCell = viewChild<TemplateRef<DataTableCellContext<RouteAllocationDto>>>('boardingCell');

  readonly seatColumns = computed<DataTableColumn<RouteAllocationDto>[]>(() => [
    { key: 'student', header: $localize`:@@transport.route.column.student:Student`, valueFn: (s) => s.studentName, sortable: true },
    { key: 'stop', filter: true, header: $localize`:@@transport.route.column.seatStop:Stop`, valueFn: (s) => s.stopName },
    { key: 'since', header: $localize`:@@transport.route.column.since:Seat since`, valueFn: (s) => calendarDateText(s.startedOn) },
    { key: 'boarding', header: $localize`:@@transport.route.column.boarding:Today`, sortable: false, cell: this.boardingCell() },
    { key: 'end', header: $localize`:@@transport.route.column.seatAction:Seat`, sortable: false, cell: this.endSeatCell() },
  ]);

  ngOnInit(): void {
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.loadError.set(null);
    this.transport.getRoute(undefined, this.routeId()).subscribe({
      next: (detail) => {
        this.route.set(detail);
        this.loading.set(false);
        this.loadSeats();
        this.loadHistory();
        this.loadBoardings();
        this.loadVehicle(detail);
      },
      error: () => {
        this.route.set(null);
        this.loadError.set($localize`:@@transport.route.notFound:This route could not be found.`);
        this.loading.set(false);
      },
    });
  }

  private loadVehicle(detail: TransportRouteDetailDto): void {
    if (!detail.vehicleId) {
      this.vehicle.set(null);
      return;
    }

    this.transport.getVehicles(undefined, detail.campusId).subscribe({
      next: (vehicles) => this.vehicle.set(vehicles.find((v) => v.id === detail.vehicleId) ?? null),
      error: (error: unknown) => this.toast.error(error),
    });
  }

  /** Opens the seat dialog for this route's stops and campus (EDP-71). */
  openSeatDialog(): void {
    const detail = this.route();
    if (detail === null) {
      return;
    }
    const data: TransportSeatData = { routeId: detail.id, campusId: detail.campusId, stops: detail.stops };
    this.dialog
      .open(TransportSeatDialog, { ...FORM_DIALOG, data })
      .afterClosed()
      .subscribe((saved: boolean | undefined) => {
        if (saved) {
          this.loadSeats();
        }
      });
  }

  /** Asks first: an ended seat cannot be opened again, the student needs a new one. */
  confirmEndSeat(seat: RouteAllocationDto): void {
    this.confirmation
      .ask({
        kind: 'warning',
        title: $localize`:@@transport.route.endSeatTitle:End this seat?`,
        item: seat.studentName,
        message: $localize`:@@transport.route.endSeatMessage:The seat becomes free today and is not billed from the next period.`,
        confirmLabel: $localize`:@@transport.route.endSeat:End seat`,
      })
      .subscribe((confirmed) => {
        if (confirmed) {
          this.endSeat(seat);
        }
      });
  }

  /** Ends a student's seat today. The seat frees up and stops being billed from the next period (EDP-71). */
  private endSeat(seat: RouteAllocationDto): void {
    this.transport.endStudentSeat(undefined, this.routeId(), seat.id).subscribe({
      next: () => {
        this.toast.success($localize`:@@transport.route.seatEnded:The seat has ended.`);
        this.loadSeats();
      },
      error: (error: unknown) => this.toast.error(error),
    });
  }

  /** The words for one recorded change, in the reader's language. */
  protected actionText(action: ChangeAuditAction): string {
    switch (action) {
      case ChangeAuditAction.Added:
        return $localize`:@@transport.route.historyAdded:Created`;
      case ChangeAuditAction.Modified:
        return $localize`:@@transport.route.historyModified:Changed`;
      case ChangeAuditAction.Removed:
        return $localize`:@@transport.route.historyRemoved:Removed`;
    }
  }

  /** Logs that the student of this seat got on (Boarded) or off (Dropped) the vehicle now (EDP-71). */
  logBoarding(seat: RouteAllocationDto, kind: BoardingKind): void {
    this.transport.recordBoarding(undefined, this.routeId(), new RecordBoardingCommand({ allocationId: seat.id, kind })).subscribe({
      next: () => {
        this.toast.success($localize`:@@transport.route.boardingLogged:The boarding has been logged.`);
        this.loadBoardings();
      },
      error: (error: unknown) => this.toast.error(error),
    });
  }

  /** The words for one logged boarding, in the reader's language. */
  protected boardingText(kind: BoardingKind): string {
    return kind === BoardingKind.Boarded
      ? $localize`:@@transport.route.boardedText:Got on`
      : $localize`:@@transport.route.droppedText:Got off`;
  }

  private loadBoardings(): void {
    this.transport.getRouteBoardings(undefined, this.routeId(), undefined).subscribe({
      next: (entries) => this.boardings.set(entries),
      error: (error: unknown) => {
        this.boardings.set([]);
        this.toast.error(error);
      },
    });
  }

  private loadHistory(): void {
    this.audit.getChangeAudit(0, 20, 'TransportRoute', this.routeId(), undefined, undefined).subscribe({
      next: (entries) => this.history.set(entries),
      error: (error: unknown) => {
        this.history.set([]);
        this.toast.error(error);
      },
    });
  }

  private loadSeats(): void {
    this.transport.getRouteAllocations(undefined, this.routeId()).subscribe({
      next: (seats) => this.seats.set(seats),
      error: (error: unknown) => {
        this.seats.set([]);
        this.toast.error(error);
      },
    });
  }
}
