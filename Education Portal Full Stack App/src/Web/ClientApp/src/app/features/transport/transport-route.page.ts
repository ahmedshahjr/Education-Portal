import { ChangeDetectionStrategy, Component, inject, input, OnInit, signal } from '@angular/core';
import { MatDialog } from '@angular/material/dialog';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { RouterLink } from '@angular/router';
import { DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { ToastService } from '../../shared/services/toast.service';
import { RouteAllocationDto, RouteStopDto, TransportClient, TransportRouteDetailDto } from '../../web-api-client';
import { TransportSeatData, TransportSeatDialog } from './transport-seat.dialog';
import { calendarDateText } from './transport.logic';

/** One stop's pickup time as `HH:mm`, from the server's `HH:mm:ss`. */
export function pickupTimeText(value: string): string {
  return value.slice(0, 5);
}

/**
 * One transport route with its stops in pickup order (EDP-71). The route comes from the server, which checks the Transport module,
 * the View right and the campus on every request. Another school's route, or an unknown one, shows the same "not found" message.
 */
@Component({
  selector: 'app-transport-route-page',
  imports: [MatButtonModule, MatCardModule, RouterLink, DataTableComponent, EmptyStateComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './transport-route.page.html',
  styleUrl: './transport-route.page.css',
})
export class TransportRoutePage implements OnInit {
  private readonly transport = inject(TransportClient);
  private readonly dialog = inject(MatDialog);
  private readonly toast = inject(ToastService);

  /** The route's public id, from the URL (`/transport/routes/:routeId`). */
  readonly routeId = input.required<string>();

  readonly route = signal<TransportRouteDetailDto | null>(null);
  readonly loadError = signal<string | null>(null);
  readonly loading = signal(false);
  readonly seats = signal<readonly RouteAllocationDto[]>([]);

  readonly stopColumns: DataTableColumn<RouteStopDto>[] = [
    { key: 'sequence', header: $localize`:@@transport.route.column.sequence:Order`, valueFn: (s) => s.sequence, align: 'right' },
    { key: 'name', header: $localize`:@@transport.route.column.stop:Stop`, valueFn: (s) => s.name, sortable: true },
    { key: 'pickup', header: $localize`:@@transport.route.column.pickup:Pickup time`, valueFn: (s) => pickupTimeText(s.pickupTime) },
  ];

  readonly seatColumns: DataTableColumn<RouteAllocationDto>[] = [
    { key: 'student', header: $localize`:@@transport.route.column.student:Student`, valueFn: (s) => s.studentName, sortable: true },
    { key: 'stop', header: $localize`:@@transport.route.column.seatStop:Stop`, valueFn: (s) => s.stopName },
    { key: 'since', header: $localize`:@@transport.route.column.since:Seat since`, valueFn: (s) => calendarDateText(s.startedOn) },
  ];

  ngOnInit(): void {
    this.load();
  }

  private load(): void {
    this.loading.set(true);
    this.loadError.set(null);
    this.transport.getRoute(undefined, this.routeId()).subscribe({
      next: (detail) => {
        this.route.set(detail);
        this.loading.set(false);
        this.loadSeats();
      },
      error: () => {
        this.route.set(null);
        this.loadError.set($localize`:@@transport.route.notFound:This route could not be found.`);
        this.loading.set(false);
      },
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
      .open(TransportSeatDialog, { data, autoFocus: 'first-tabbable', width: '520px' })
      .afterClosed()
      .subscribe((saved: boolean | undefined) => {
        if (saved) {
          this.loadSeats();
        }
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
