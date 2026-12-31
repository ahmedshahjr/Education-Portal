import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { fromPickerDate } from '../../shared/date/picker-date';
import { ToastService } from '../../shared/services/toast.service';
import { AcademicsLookups } from '../academics/academics-lookups.service';
import { ExamPaperApi } from './exam-terms.api';
import { PAPER_WEIGHT_MAX, paperMarksProblem } from './exam-terms.logic';

export interface ExamPaperFormData {
  readonly examTermId: string;
}

/** The same rule as on the server: the passing marks cannot be above the maximum. The fields check their own lower limits. */
function passingWithinMaximum(group: AbstractControl): ValidationErrors | null {
  const { maximumMarks, passingMarks } = group.value as { maximumMarks: number; passingMarks: number };
  return passingMarks >= 0 && paperMarksProblem(maximumMarks, passingMarks) === 'passing' ? { passingMarks: true } : null;
}

/** Adds the paper of a course to an exam term. Closes with true when it is saved. */
@Component({
  selector: 'app-exam-paper-form-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatDatepickerModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './exam-paper-form.dialog.html',
})
export class ExamPaperFormDialog {
  private readonly data = inject<ExamPaperFormData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<ExamPaperFormDialog, boolean>>(MatDialogRef);
  private readonly api = inject(ExamPaperApi);
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  /** The courses the term screen has read. */
  protected readonly lookups = inject(AcademicsLookups);

  protected readonly weightMax = PAPER_WEIGHT_MAX;
  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly form = inject(FormBuilder).nonNullable.group(
    {
      courseId: ['', Validators.required],
      paperDate: [null as Date | null, Validators.required],
      maximumMarks: [100, [Validators.required, Validators.min(0.01)]],
      passingMarks: [40, [Validators.required, Validators.min(0)]],
      weight: [100, [Validators.required, Validators.min(0), Validators.max(PAPER_WEIGHT_MAX)]],
    },
    { validators: [passingWithinMaximum] }
  );

  protected save(): void {
    if (this.saving() || !readyToSave(this.form, this.host)) {
      return;
    }
    const value = this.form.getRawValue();
    this.saving.set(true);
    this.errors.set([]);
    this.api.createPaper({ examTermId: this.data.examTermId, ...value, paperDate: fromPickerDate(value.paperDate) }).subscribe({
      next: () => {
        this.toast.success($localize`:@@examTerms.paperAdded:Paper added.`);
        this.dialogRef.close(true);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
