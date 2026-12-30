import { ChangeDetectionStrategy, Component, computed, ElementRef, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import { IAssessmentDto, RecordScoreCommand, ScoresClient } from '../../web-api-client';
import { AcademicsLookups } from '../academics/academics-lookups.service';
import { personName } from '../academics/academics.logic';
import { scorePercent } from './exams.logic';

export interface ScoreFormData {
  /** The assessments of the chosen course. */
  readonly assessments: readonly IAssessmentDto[];
  /** The assessment to start with, or empty. */
  readonly assessmentId: string;
}

/** Records a student's score in an assessment. Closes with the id of that assessment, so the next score can start with it. */
@Component({
  selector: 'app-score-form-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './score-form.dialog.html',
})
export class ScoreFormDialog {
  protected readonly data = inject<ScoreFormData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<ScoreFormDialog, string>>(MatDialogRef);
  private readonly client = inject(ScoresClient);
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  /** The students the assessments screen has read. */
  protected readonly lookups = inject(AcademicsLookups);

  protected readonly personName = personName;
  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    assessmentId: [this.data.assessmentId, Validators.required],
    studentId: ['', Validators.required],
    value: [0, [Validators.required, Validators.min(0)]],
  });

  private readonly typed = toSignal(this.form.valueChanges, { initialValue: this.form.value });

  /** What the score typed so far is worth in percent, shown under the field. */
  protected readonly percent = computed(() => {
    const { assessmentId, value } = this.typed();
    const assessment = this.data.assessments.find((a) => a.id === assessmentId);
    return assessment ? scorePercent(Number(value) || 0, assessment.maximumScore) : null;
  });

  protected save(): void {
    if (this.saving() || !readyToSave(this.form, this.host)) {
      return;
    }
    const value = this.form.getRawValue();
    this.saving.set(true);
    this.errors.set([]);
    this.client.recordScore(value.assessmentId, value.studentId, new RecordScoreCommand({ value: Number(value.value) })).subscribe({
      next: () => {
        this.toast.success($localize`:@@exams.scoreSaved:Score saved.`);
        this.dialogRef.close(value.assessmentId);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
