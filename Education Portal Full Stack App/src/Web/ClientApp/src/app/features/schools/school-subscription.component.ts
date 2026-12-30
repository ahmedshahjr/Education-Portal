import { DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, effect, inject, input, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { MatSlideToggle, MatSlideToggleModule } from '@angular/material/slide-toggle';
import { ToastService } from '../../shared/services/toast.service';
import { Observable } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { LocalDatePipe } from '../../core/i18n/local-date.pipe';
import { ConfirmDialogData } from '../../shared/components/confirm-dialog/confirm-dialog.component';
import { ConfirmationService } from '../../shared/components/confirm-dialog/confirmation.service';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { FORM_DIALOG } from '../../shared/components/entity-form/form-dialog.component';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { BadgeTone, StatusBadgeComponent } from '../../shared/components/status-badge/status-badge.component';
import {
  PlanDto,
  PlansClient,
  SchoolsClient,
  SchoolSummaryDto,
  SubscriptionDto,
  SubscriptionStatus,
} from '../../web-api-client';
import { SubscriptionFormData, SubscriptionFormDialog } from './subscription-form.dialog';

/**
 * Master portal: one school's plan. Without a subscription the master starts one (plan, billing cycle, trial). With one,
 * the master turns the plan on or off with the switch (off suspends it, on reactivates it), extends the period and
 * changes the plan. Modules and invoices have their own tabs. Changes take effect at once with no credit or charge for the
 * current period (ADR-014). Master tenant administrators only; the server enforces it.
 */
@Component({
  selector: 'app-school-subscription',
  imports: [
    DecimalPipe,
    LocalDatePipe,
    MatCardModule,
    MatButtonModule,
    MatSlideToggleModule,
    LoadingStateComponent,
    EmptyStateComponent,
    StatusBadgeComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './school-subscription.component.html',
  styleUrl: './school-subscription.component.css',
})
export class SchoolSubscriptionComponent {
  private readonly schools = inject(SchoolsClient);
  private readonly plansClient = inject(PlansClient);
  private readonly toast = inject(ToastService);
  private readonly dialog = inject(MatDialog);
  private readonly confirmation = inject(ConfirmationService);

  readonly school = input.required<SchoolSummaryDto>();

  protected readonly subscription = signal<SubscriptionDto | null>(null);
  protected readonly hasNone = signal(false);
  protected readonly loadError = signal<string | null>(null);
  protected readonly plans = signal<readonly PlanDto[]>([]);
  protected readonly busy = signal(false);

  constructor() {
    this.plansClient.getPlans().subscribe({ next: (plans) => this.plans.set(plans.filter((p) => p.isActive)) });
    effect(() => {
      this.school();
      this.load();
    });
  }

  /** Suspended and past-due plans are not running; the switch shows whether the plan is on. */
  protected isOn(sub: SubscriptionDto): boolean {
    return sub.status !== SubscriptionStatus.Suspended && sub.status !== SubscriptionStatus.Cancelled;
  }

  protected load(): void {
    this.loadError.set(null);
    this.subscription.set(null);
    this.hasNone.set(false);

    this.schools.getSchoolSubscription(this.school().id).subscribe({
      next: (subscription) => this.subscription.set(subscription),
      error: (error: unknown) => {
        if (isNotFound(error)) {
          this.hasNone.set(true);
        } else {
          this.loadError.set(problemMessages(error)[0]);
        }
      },
    });
  }

  protected tone(status: SubscriptionStatus): BadgeTone {
    switch (status) {
      case SubscriptionStatus.Active:
        return 'success';
      case SubscriptionStatus.Trial:
        return 'primary';
      case SubscriptionStatus.PastDue:
      case SubscriptionStatus.Suspended:
        return 'warning';
      default:
        return 'error';
    }
  }

  /**
   * The plan switch. Turning it off suspends the plan (modules off, data kept) after a confirm step; turning it on
   * reactivates it. If the master says no, the switch goes back to where it was.
   */
  protected togglePlan(toggle: MatSlideToggle, on: boolean): void {
    if (on) {
      this.run(this.schools.reactivateSubscription(this.school().id), $localize`:@@subscription.reactivated:Plan activated.`);
      return;
    }
    const data: ConfirmDialogData = {
      kind: 'warning',
      title: $localize`:@@subscription.deactivateTitle:Deactivate this plan?`,
      item: this.school().name,
      message: $localize`:@@subscription.deactivateMessage:The school loses access to its modules until the plan is activated again. Its data is kept.`,
      confirmLabel: $localize`:@@subscription.deactivate:Deactivate`,
    };
    this.confirmation.ask(data).subscribe((confirmed) => {
      if (confirmed === true) {
        this.run(this.schools.suspendSubscription(this.school().id), $localize`:@@subscription.suspended:Plan deactivated.`);
      } else {
        toggle.checked = true;
      }
    });
  }

  protected openForm(kind: SubscriptionFormData['kind']): void {
    const data: SubscriptionFormData = { kind, schoolId: this.school().id, plans: this.plans() };
    this.dialog
      .open<SubscriptionFormDialog, SubscriptionFormData, boolean>(SubscriptionFormDialog, { ...FORM_DIALOG, data })
      .afterClosed()
      .subscribe((saved) => {
        if (saved) {
          this.load();
        }
      });
  }

  /** Runs one change, tells the master what happened and reloads, so the screen always shows what the server holds. */
  private run(request: Observable<unknown>, done: string): void {
    this.busy.set(true);
    request.subscribe({
      next: () => {
        this.busy.set(false);
        this.toast.success(done);
        this.load();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.toast.error(error);
        this.load();
      },
    });
  }
}

function isNotFound(error: unknown): boolean {
  return typeof error === 'object' && error !== null && 'status' in error && Number(error.status) === 404;
}
