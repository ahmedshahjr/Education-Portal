import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatSlideToggleModule } from '@angular/material/slide-toggle';
import { Observable } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import { CreatePlanCommand, ModuleCode, ModuleDto, PlanDto, PlansClient, UpdatePlanCommand } from '../../web-api-client';

/** The longest texts of a plan (Plan.CodeMaxLength, NameMaxLength, DescriptionMaxLength). */
const PLAN_CODE_MAX_LENGTH = 50;
const PLAN_NAME_MAX_LENGTH = 100;
const PLAN_DESCRIPTION_MAX_LENGTH = 500;

export interface PlanDialogData {
  /** The plan to change; none adds one. */
  readonly plan?: PlanDto;
  readonly paidModules: readonly ModuleDto[];
}

/** Adds or changes a plan, a named bundle of paid modules. The code of an existing plan is fixed. Closes with true after a save. */
@Component({
  selector: 'app-plan-dialog',
  imports: [ReactiveFormsModule, MatFormFieldModule, MatInputModule, MatSelectModule, MatSlideToggleModule, FormDialogComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './plan.dialog.html',
})
export class PlanDialog {
  private readonly client = inject(PlansClient);
  private readonly toast = inject(ToastService);
  private readonly dialogRef = inject<MatDialogRef<PlanDialog, boolean>>(MatDialogRef);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  protected readonly data = inject<PlanDialogData>(MAT_DIALOG_DATA);
  protected readonly heading = this.data.plan ? $localize`:@@pricing.editPlanTitle:Edit plan` : $localize`:@@pricing.addPlan:Add plan`;

  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  readonly form = inject(FormBuilder).nonNullable.group({
    code: [
      { value: this.data.plan?.code ?? '', disabled: this.data.plan !== undefined },
      [Validators.required, Validators.maxLength(PLAN_CODE_MAX_LENGTH), Validators.pattern(/^[A-Z][A-Z0-9_]*$/)],
    ],
    name: [this.data.plan?.name ?? '', [Validators.required, Validators.maxLength(PLAN_NAME_MAX_LENGTH)]],
    description: [this.data.plan?.description ?? '', [Validators.maxLength(PLAN_DESCRIPTION_MAX_LENGTH)]],
    modules: [[...(this.data.plan?.modules ?? [])] as ModuleCode[]],
    isActive: [this.data.plan?.isActive ?? true],
  });

  protected save(): void {
    if (this.busy() || !readyToSave(this.form, this.host)) {
      return;
    }
    const value = this.form.getRawValue();
    const fields = { name: value.name.trim(), description: value.description.trim(), modules: value.modules };
    const plan = this.data.plan;
    const request: Observable<unknown> = plan
      ? this.client.updatePlan(plan.id, new UpdatePlanCommand({ ...fields, id: plan.id, isActive: value.isActive }))
      : this.client.createPlan(new CreatePlanCommand({ ...fields, code: value.code.trim() }));

    this.busy.set(true);
    this.errors.set([]);
    request.subscribe({
      next: () => {
        this.toast.success(plan ? $localize`:@@pricing.planSaved:Plan saved.` : $localize`:@@pricing.planAdded:Plan added.`);
        this.dialogRef.close(true);
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
