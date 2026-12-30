import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { leaveTypeLabel } from '../../shared/labels/hr-labels';
import { LeaveClient, LeaveType, SetLeaveAllowanceCommand } from '../../web-api-client';
import { LEAVE_TYPES } from './staff-leave.logic';

/** A leave allowance is 0 to 366 days a year on the server (EDP-63). */
const ALLOWANCE_MAX_DAYS = 366;

/** Whose allowance is set, on which campus and for which year. */
export interface StaffLeaveAllowanceData {
  readonly staffId: string;
  readonly staffName: string;
  readonly campusId: string;
  readonly year: number;
}

/** Sets how many days of one leave type a staff member may take in a year (EDP-63). */
@Component({
  selector: 'app-staff-leave-allowance-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './staff-leave-allowance.dialog.html',
})
export class StaffLeaveAllowanceDialog {
  private readonly data = inject<StaffLeaveAllowanceData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<StaffLeaveAllowanceDialog, boolean>>(MatDialogRef);
  private readonly leave = inject(LeaveClient);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly subject = `${this.data.staffName} · ${this.data.year}`;
  protected readonly types = LEAVE_TYPES;
  protected readonly typeLabel = leaveTypeLabel;
  protected readonly maxDays = ALLOWANCE_MAX_DAYS;
  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly form = inject(FormBuilder).nonNullable.group({
    type: [LeaveType.Annual, [Validators.required]],
    days: [0, [Validators.required, Validators.min(0), Validators.max(ALLOWANCE_MAX_DAYS)]],
  });

  protected save(): void {
    if (this.saving() || !readyToSave(this.form, this.host)) {
      return;
    }
    const { staffId, campusId, year } = this.data;
    this.saving.set(true);
    this.errors.set([]);
    this.leave.setLeaveAllowance(undefined, new SetLeaveAllowanceCommand({ staffId, campusId, year, ...this.form.getRawValue() })).subscribe({
      next: () => this.dialogRef.close(true),
      error: (error: unknown) => {
        this.saving.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
