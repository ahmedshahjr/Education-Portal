import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../../core/http/problem-details';
import { readyToSave } from '../../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../../shared/components/entity-form/form-dialog.component';
import { AdmissionEnquiryDto, AdmissionsClient, AssessmentKind, ScheduleEnquiryAssessmentCommand } from '../../../web-api-client';

/** Schedules an entrance test or interview for the child (EDP-28). */
@Component({
  selector: 'app-enquiry-assessment-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './enquiry-assessment.dialog.html',
})
export class EnquiryAssessmentDialog {
  protected readonly data = inject<AdmissionEnquiryDto>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<EnquiryAssessmentDialog, boolean>>(MatDialogRef);
  private readonly client = inject(AdmissionsClient);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly kinds = Object.values(AssessmentKind);
  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly form = inject(FormBuilder).nonNullable.group({
    kind: [AssessmentKind.Test as AssessmentKind, Validators.required],
    scheduledAt: ['', Validators.required],
    maxMarks: [100, [Validators.required, Validators.min(0.01)]],
  });

  protected save(): void {
    if (this.saving() || !readyToSave(this.form, this.host)) {
      return;
    }
    this.saving.set(true);
    this.errors.set([]);
    const { kind, scheduledAt, maxMarks } = this.form.getRawValue();
    const enquiryId = this.data.id;
    this.client.scheduleAssessment(enquiryId, new ScheduleEnquiryAssessmentCommand({ enquiryId, kind, scheduledAt: new Date(scheduledAt), maxMarks })).subscribe({
      next: () => this.dialogRef.close(true),
      error: (error: unknown) => {
        this.saving.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
