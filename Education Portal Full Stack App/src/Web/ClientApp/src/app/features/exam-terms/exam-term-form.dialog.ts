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
import { CreateExamTermCommand, ExamTermsClient } from '../../web-api-client';
import { ACADEMIC_YEAR_MAX_LENGTH, EXAM_TERM_NAME_MAX_LENGTH } from './exam-terms.logic';

interface NamedOption {
  readonly id: string;
  readonly name: string;
}

export interface ExamTermFormData {
  readonly campuses: readonly NamedOption[];
  readonly scales: readonly NamedOption[];
  /** The campus to start with, or empty. */
  readonly campusId: string;
}

/** Adds an exam term to a campus, with the grading scale its marks are read with. Closes with true when it is saved. */
@Component({
  selector: 'app-exam-term-form-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './exam-term-form.dialog.html',
})
export class ExamTermFormDialog {
  protected readonly data = inject<ExamTermFormData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<ExamTermFormDialog, boolean>>(MatDialogRef);
  private readonly client = inject(ExamTermsClient);
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly nameMax = EXAM_TERM_NAME_MAX_LENGTH;
  protected readonly yearMax = ACADEMIC_YEAR_MAX_LENGTH;
  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    name: ['', [Validators.required, Validators.maxLength(EXAM_TERM_NAME_MAX_LENGTH)]],
    academicYear: ['', [Validators.required, Validators.maxLength(ACADEMIC_YEAR_MAX_LENGTH)]],
    campusId: [this.data.campusId, Validators.required],
    gradingScaleId: ['', Validators.required],
  });

  protected save(): void {
    if (this.saving() || !readyToSave(this.form, this.host)) {
      return;
    }
    const value = this.form.getRawValue();
    this.saving.set(true);
    this.errors.set([]);
    this.client.createExamTerm(new CreateExamTermCommand({ ...value, name: value.name.trim(), academicYear: value.academicYear.trim() })).subscribe({
      next: () => {
        this.toast.success($localize`:@@examTerms.created:Exam term created.`);
        this.dialogRef.close(true);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
