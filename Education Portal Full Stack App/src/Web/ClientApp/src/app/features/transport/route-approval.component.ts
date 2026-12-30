import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { LocalDatePipe } from '../../core/i18n/local-date.pipe';
import { MODULE_CODES } from '../../core/modules/modules.service';
import { RightsService } from '../../core/rights/rights.service';
import { ToastService } from '../../shared/services/toast.service';
import { AccessRight, ApproveRouteChangesCommand, RouteApprovalDto, TransportClient } from '../../web-api-client';

/**
 * Whether a route's changes wait for approval, and the button for a second person to approve them (EDP-90). The server
 * checks the right, the campus and who made the changes again.
 */
@Component({
  selector: 'app-route-approval',
  imports: [MatButtonModule, LocalDatePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './route-approval.component.html',
  styleUrl: './route-approval.component.css',
})
export class RouteApprovalComponent {
  private readonly transport = inject(TransportClient);
  private readonly rights = inject(RightsService);
  private readonly toast = inject(ToastService);

  readonly routeId = input.required<string>();
  readonly campusId = input.required<string>();
  readonly approval = input.required<RouteApprovalDto>();

  /** Raised after an approval, or a refused one, so the page reads the route again. */
  readonly changed = output<void>();

  protected readonly saving = signal(false);

  protected mayApprove(): boolean {
    return this.rights.can(MODULE_CODES.transport, AccessRight.Approve, this.campusId());
  }

  protected approve(): void {
    this.saving.set(true);
    const command = new ApproveRouteChangesCommand({ changeNumber: this.approval().changeNumber });
    this.transport.approveRouteChanges(undefined, this.routeId(), command).subscribe({
      next: () => {
        this.saving.set(false);
        this.toast.success($localize`:@@transport.approval.done:The changes have been approved.`);
        this.changed.emit();
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.toast.error(error);
        this.changed.emit();
      },
    });
  }
}
