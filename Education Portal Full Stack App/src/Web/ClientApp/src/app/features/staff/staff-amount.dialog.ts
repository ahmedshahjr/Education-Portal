import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { Observable } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import { RequestSalaryChangeCommand, SetStaffAllowanceCommand, StaffProfilesClient } from '../../web-api-client';
import { allowanceValidator, STAFF_SALARY_MAX } from './staff.logic';

export interface StaffAmountData {
  readonly kind: 'salary' | 'allowance';
  readonly staffId: string;
  readonly staffName: string;
  /** The amount the form starts with; empty for a new salary. */
  readonly amount: number | null;
}

/**
 * Asks for a new monthly salary, which another person approves, or sets the monthly allowance, where 0 removes it (EDP-52).
 * The server checks the limits again.
 */
@Component({
  selector: 'app-staff-amount-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatInputModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './staff-amount.dialog.html',
})
export class StaffAmountDialog {
  protected readonly data = inject<StaffAmountData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<StaffAmountDialog, boolean>>(MatDialogRef);
  private readonly staff = inject(StaffProfilesClient);
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly isSalary = this.data.kind === 'salary';
  protected readonly heading = this.isSalary ? $localize`:@@staff.salaryTitle:Request a salary change` : $localize`:@@staff.allowanceTitle:Set the monthly allowance`;
  protected readonly maxAmount = STAFF_SALARY_MAX;
  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly form = inject(FormBuilder).group({
    amount: [
      this.data.amount,
      this.isSalary ? [Validators.required, Validators.min(0.01), Validators.max(STAFF_SALARY_MAX)] : [Validators.required, allowanceValidator()],
    ],
  });

  protected save(): void {
    const amount = this.form.getRawValue().amount;
    if (this.saving() || !readyToSave(this.form, this.host) || amount === null) {
      return;
    }
    this.saving.set(true);
    this.errors.set([]);
    this.request(amount).subscribe({
      next: () => {
        this.toast.success(this.isSalary ? $localize`:@@staff.salaryRequested:Salary change requested.` : $localize`:@@staff.allowanceSaved:Monthly allowance saved.`);
        this.dialogRef.close(true);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }

  private request(amount: number): Observable<unknown> {
    const id = this.data.staffId;
    return this.isSalary
      ? this.staff.requestSalaryChange(id, new RequestSalaryChangeCommand({ staffId: id, amount }))
      : this.staff.setAllowance(id, new SetStaffAllowanceCommand({ id, amount }));
  }
}
