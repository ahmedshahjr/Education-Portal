import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { employeeLoanAdjustmentLabel } from '../../shared/labels/loan-labels';
import { ToastService } from '../../shared/services/toast.service';
import { EmployeeLoanAdjustmentType, EmployeeLoanClient, SettleEmployeeLoanCommand } from '../../web-api-client';
import { dateKey } from '../academic-calendar/academic-calendar.logic';

/** The server's limit (EmployeeLoanAdjustment.NoteMaxLength). */
const NOTE_MAX_LENGTH = 500;

/**
 * Records that the balance of one active loan was repaid outside its schedule (EDP-58): an early settlement or a final-exit
 * deduction. The server decides who may record it and refuses the requester and the borrower.
 */
@Component({
  selector: 'app-loan-settlement-form',
  imports: [ReactiveFormsModule, MatButtonModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  templateUrl: './loan-settlement-form.component.html',
  styleUrl: './loan-settlement-form.component.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LoanSettlementFormComponent {
  private readonly loans = inject(EmployeeLoanClient);
  private readonly toast = inject(ToastService);
  private readonly fb = inject(FormBuilder);

  readonly loanId = input.required<string>();
  readonly settled = output<void>();

  protected readonly types = [EmployeeLoanAdjustmentType.EarlySettlement, EmployeeLoanAdjustmentType.FinalExitDeduction];
  protected readonly maxLength = NOTE_MAX_LENGTH;
  protected readonly today = dateKey(new Date());
  protected readonly busy = signal(false);

  protected readonly form = this.fb.nonNullable.group({
    type: [EmployeeLoanAdjustmentType.EarlySettlement, [Validators.required]],
    settledOn: [dateKey(new Date()), [Validators.required]],
    note: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(NOTE_MAX_LENGTH)]],
  });

  protected typeLabel(type: EmployeeLoanAdjustmentType): string {
    return employeeLoanAdjustmentLabel(type);
  }

  protected isInFuture(): boolean {
    return this.form.controls.settledOn.value > this.today;
  }

  protected settle(): void {
    if (this.form.invalid || this.isInFuture() || this.busy()) {
      this.form.markAllAsTouched();
      return;
    }
    const value = this.form.getRawValue();
    const [year, month, day] = value.settledOn.split('-').map(Number);
    const command = new SettleEmployeeLoanCommand({
      loanId: this.loanId(),
      type: value.type,
      settledOn: new Date(year, month - 1, day),
      note: value.note.trim(),
    });
    this.busy.set(true);
    this.loans.settle(this.loanId(), undefined, command).subscribe({
      next: () => {
        this.busy.set(false);
        this.settled.emit();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.toast.error(error);
      },
    });
  }
}
