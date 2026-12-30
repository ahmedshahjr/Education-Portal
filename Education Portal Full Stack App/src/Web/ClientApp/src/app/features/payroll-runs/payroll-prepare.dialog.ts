import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import { CampusDto, PayrollRunsClient, PreparePayrollRunCommand } from '../../web-api-client';

export interface PayrollPrepareData {
  readonly campuses: readonly CampusDto[];
  /** The campus whose runs are listed. */
  readonly campusId: string;
}

/** Prepares the payroll run of a campus for one month (EDP-59). A second person approves it. Closes with the campus of the run. */
@Component({
  selector: 'app-payroll-prepare-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatDatepickerModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './payroll-prepare.dialog.html',
})
export class PayrollPrepareDialog {
  protected readonly data = inject<PayrollPrepareData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<PayrollPrepareDialog, string>>(MatDialogRef);
  private readonly runs = inject(PayrollRunsClient);
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    campusId: [this.data.campusId, Validators.required],
    billingMonth: [null as Date | null, Validators.required],
  });

  protected save(): void {
    if (this.saving() || !readyToSave(this.form, this.host)) {
      return;
    }
    const { campusId, billingMonth } = this.form.getRawValue();
    const month = new Date(billingMonth!.getFullYear(), billingMonth!.getMonth(), 1);
    this.saving.set(true);
    this.errors.set([]);
    this.runs.prepare(new PreparePayrollRunCommand({ campusId, billingMonth: month })).subscribe({
      next: () => {
        this.toast.success($localize`:@@payrollRuns.prepared:The payroll run is prepared. A second person must approve it.`);
        this.dialogRef.close(campusId);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
