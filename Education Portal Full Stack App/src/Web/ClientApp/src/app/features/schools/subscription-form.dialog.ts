import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { Observable } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import {
  BillingCycle,
  ChangeSubscriptionPlanCommand,
  CreateSubscriptionCommand,
  ExtendSubscriptionCommand,
  PlanDto,
  SchoolsClient,
} from '../../web-api-client';

/** Limits shared with the server (Subscription.MaxTrialDays, Subscription.MaxExtensionDays); the server checks again. */
export const MAX_TRIAL_DAYS = 90;
export const MAX_EXTENSION_DAYS = 366;

export interface SubscriptionFormData {
  readonly kind: 'start' | 'extend' | 'changePlan';
  readonly schoolId: string;
  readonly plans: readonly PlanDto[];
}

/**
 * Starts a school's subscription, extends its period or changes its plan. Each takes effect at once with no credit or
 * charge for the current period (ADR-014). Closes with true when the server saved it.
 */
@Component({
  selector: 'app-subscription-form-dialog',
  imports: [ReactiveFormsModule, MatFormFieldModule, MatInputModule, MatSelectModule, FormDialogComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './subscription-form.dialog.html',
})
export class SubscriptionFormDialog {
  protected readonly data = inject<SubscriptionFormData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<SubscriptionFormDialog, boolean>>(MatDialogRef);
  private readonly schools = inject(SchoolsClient);
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly heading = {
    start: $localize`:@@subscription.startTitle:Start a subscription`,
    extend: $localize`:@@subscription.extendTitle:Extend the period`,
    changePlan: $localize`:@@subscription.changePlan:Change plan`,
  }[this.data.kind];
  protected readonly cycles = [BillingCycle.Monthly, BillingCycle.Yearly];
  protected readonly maxTrialDays = MAX_TRIAL_DAYS;
  protected readonly maxExtensionDays = MAX_EXTENSION_DAYS;
  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    planCode: ['', Validators.required],
    billingCycle: [BillingCycle.Monthly, Validators.required],
    trialDays: [0, [Validators.required, Validators.min(0), Validators.max(MAX_TRIAL_DAYS)]],
    days: [30, [Validators.required, Validators.min(1), Validators.max(MAX_EXTENSION_DAYS)]],
  });

  constructor() {
    // Only the fields the form shows are checked.
    const { planCode, billingCycle, trialDays, days } = this.form.controls;
    const hidden = { start: [days], extend: [planCode, billingCycle, trialDays], changePlan: [billingCycle, trialDays, days] }[this.data.kind];
    hidden.forEach((control) => control.disable());
  }

  protected save(): void {
    if (this.saving() || !readyToSave(this.form, this.host)) {
      return;
    }
    this.saving.set(true);
    this.errors.set([]);
    const { request, done } = this.change();
    request.subscribe({
      next: () => {
        this.toast.success(done);
        this.dialogRef.close(true);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }

  private change(): { request: Observable<unknown>; done: string } {
    const { planCode, billingCycle, trialDays, days } = this.form.getRawValue();
    const schoolId = this.data.schoolId;
    switch (this.data.kind) {
      case 'start':
        return {
          request: this.schools.createSubscription(schoolId, new CreateSubscriptionCommand({ planCode, modules: [], billingCycle, trialDays })),
          done: $localize`:@@subscription.started:Subscription started.`,
        };
      case 'extend':
        return {
          request: this.schools.extendSubscription(schoolId, new ExtendSubscriptionCommand({ days })),
          done: $localize`:@@subscription.extended:Period extended.`,
        };
      case 'changePlan':
        return {
          request: this.schools.changeSubscriptionPlan(schoolId, new ChangeSubscriptionPlanCommand({ planCode })),
          done: $localize`:@@subscription.planChanged:Plan changed.`,
        };
    }
  }
}
