import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { problemMessages } from '../../../core/http/problem-details';
import { readyToSave } from '../../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../../shared/components/entity-form/form-dialog.component';
import { AdmissionsClient, EnquiryAssessmentDto, RecordEnquiryAssessmentResultCommand } from '../../../web-api-client';

/** The limit the server checks on an interviewer's remarks, repeated here (EnquiryAssessment). */
const ASSESSMENT_REMARKS_MAX_LENGTH = 1000;

/** The assessment to record, and the child it is for. */
export interface EnquiryResultData {
  readonly assessment: EnquiryAssessmentDto;
  readonly childName: string;
}

/** Records the score and the interviewer's remarks of one scheduled assessment (EDP-28). */
@Component({
  selector: 'app-enquiry-result-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatInputModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './enquiry-result.dialog.html',
})
export class EnquiryResultDialog {
  protected readonly data = inject<EnquiryResultData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<EnquiryResultDialog, boolean>>(MatDialogRef);
  private readonly client = inject(AdmissionsClient);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly remarksMax = ASSESSMENT_REMARKS_MAX_LENGTH;
  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly form = inject(FormBuilder).nonNullable.group({
    /** The score cannot be above the assessment's maximum marks (EnquiryAssessment.RecordResult). */
    score: [0, [Validators.required, Validators.min(0), Validators.max(this.data.assessment.maxMarks)]],
    remarks: ['', Validators.maxLength(ASSESSMENT_REMARKS_MAX_LENGTH)],
  });

  protected save(): void {
    if (this.saving() || !readyToSave(this.form, this.host)) {
      return;
    }
    this.saving.set(true);
    this.errors.set([]);
    const { score, remarks } = this.form.getRawValue();
    const assessmentId = this.data.assessment.id;
    this.client.recordAssessmentResult(assessmentId, new RecordEnquiryAssessmentResultCommand({ assessmentId, score, interviewerRemarks: remarks.trim() || undefined })).subscribe({
      next: () => this.dialogRef.close(true),
      error: (error: unknown) => {
        this.saving.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
