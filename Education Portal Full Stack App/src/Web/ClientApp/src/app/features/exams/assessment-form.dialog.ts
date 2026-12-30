import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import { AssessmentsClient, CreateAssessmentCommand } from '../../web-api-client';

export const ASSESSMENT_NAME_MAX_LENGTH = 100;

export interface AssessmentFormData {
  readonly courseId: string;
}

/**
 * Adds an assessment to a course. The weights of a course cannot add up to more than 100; the server checks that. Closes with
 * true when it is saved.
 */
@Component({
  selector: 'app-assessment-form-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatInputModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './assessment-form.dialog.html',
})
export class AssessmentFormDialog {
  private readonly data = inject<AssessmentFormData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<AssessmentFormDialog, boolean>>(MatDialogRef);
  private readonly client = inject(AssessmentsClient);
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly nameMax = ASSESSMENT_NAME_MAX_LENGTH;
  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    name: ['', [Validators.required, Validators.maxLength(ASSESSMENT_NAME_MAX_LENGTH)]],
    weight: [0, [Validators.required, Validators.min(0), Validators.max(100)]],
    maximumScore: [100, [Validators.required, Validators.min(0.01)]],
  });

  protected save(): void {
    if (this.saving() || !readyToSave(this.form, this.host)) {
      return;
    }
    const value = this.form.getRawValue();
    this.saving.set(true);
    this.errors.set([]);
    this.client.createAssessment(new CreateAssessmentCommand({ courseId: this.data.courseId, ...value, name: value.name.trim() })).subscribe({
      next: () => {
        this.toast.success($localize`:@@exams.assessmentSaved:Assessment added.`);
        this.dialogRef.close(true);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
