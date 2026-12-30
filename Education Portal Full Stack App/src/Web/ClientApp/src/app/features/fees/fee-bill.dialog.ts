import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import { BillFeesCommand, ClassLevel, FeeInvoicesClient } from '../../web-api-client';
import { classLevelLabel } from '../school-page/school-page.labels';
import { ACADEMIC_YEAR_MAX_LENGTH, BILLING_PERIOD_PATTERN, SECTION_MAX_LENGTH } from './fee-invoices.logic';

/** The campus whose students are billed. */
export interface FeeBillDialogData {
  readonly campusId: string;
  readonly campusName: string;
}

/** Bills one period of a campus, or of one grade or section of it (EDP-41). Closes with the billed period. */
@Component({
  selector: 'app-fee-bill-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './fee-bill.dialog.html',
})
export class FeeBillDialog {
  protected readonly data = inject<FeeBillDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<FeeBillDialog, string>>(MatDialogRef);
  private readonly invoices = inject(FeeInvoicesClient);
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly levelOptions = Object.values(ClassLevel);
  protected readonly levelLabel = classLevelLabel;
  protected readonly maxAcademicYear = ACADEMIC_YEAR_MAX_LENGTH;
  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    academicYear: ['', [Validators.required, Validators.maxLength(ACADEMIC_YEAR_MAX_LENGTH)]],
    billingPeriod: ['', [Validators.required, Validators.pattern(BILLING_PERIOD_PATTERN)]],
    level: [null as ClassLevel | null],
    section: ['', Validators.maxLength(SECTION_MAX_LENGTH)],
  });

  protected save(): void {
    if (this.saving() || !readyToSave(this.form, this.host)) {
      return;
    }
    const { academicYear, billingPeriod, level, section } = this.form.getRawValue();
    this.saving.set(true);
    this.errors.set([]);
    this.invoices
      .billFees(
        new BillFeesCommand({
          campusId: this.data.campusId,
          academicYear,
          billingPeriod,
          level: (level ?? undefined) as unknown as BillFeesCommand['level'],
          section: section.trim() || undefined,
        }),
      )
      .subscribe({
        next: () => {
          this.toast.success($localize`:@@fees.billed:The period is billed.`);
          this.dialogRef.close(billingPeriod);
        },
        error: (error: unknown) => {
          this.saving.set(false);
          this.errors.set(problemMessages(error));
        },
      });
  }
}
