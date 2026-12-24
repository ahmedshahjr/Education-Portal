import { ChangeDetectionStrategy, Component, inject, input, OnInit, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { RouterLink } from '@angular/router';
import { DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { RouteStopDto, TransportClient, TransportRouteDetailDto } from '../../web-api-client';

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

  /** The route's public id, from the URL (`/transport/routes/:routeId`). */
  readonly routeId = input.required<string>();

  readonly route = signal<TransportRouteDetailDto | null>(null);
  readonly loadError = signal<string | null>(null);
  readonly loading = signal(false);

  readonly stopColumns: DataTableColumn<RouteStopDto>[] = [
    { key: 'sequence', header: $localize`:@@transport.route.column.sequence:Order`, valueFn: (s) => s.sequence, align: 'right' },
    { key: 'name', header: $localize`:@@transport.route.column.stop:Stop`, valueFn: (s) => s.name, sortable: true },
    { key: 'pickup', header: $localize`:@@transport.route.column.pickup:Pickup time`, valueFn: (s) => pickupTimeText(s.pickupTime) },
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
      },
      error: () => {
        this.route.set(null);
        this.loadError.set($localize`:@@transport.route.notFound:This route could not be found.`);
        this.loading.set(false);
      },
    });
  }
}
