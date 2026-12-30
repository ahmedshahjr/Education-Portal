import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import { EnrolmentsClient, EnrolStudentCommand } from '../../web-api-client';
import { AcademicsLookups } from './academics-lookups.service';
import { offeringLabel, personName } from './academics.logic';

export interface EnrolStudentData {
  /** The class to start with, or empty. */
  readonly classOfferingId: string;
}

/** Enrols a student in a class offering. Closes with the id of that class when it is saved, so the next student can start with it. */
@Component({
  selector: 'app-enrol-student-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './enrol-student.dialog.html',
})
export class EnrolStudentDialog {
  private readonly dialogRef = inject<MatDialogRef<EnrolStudentDialog, string>>(MatDialogRef);
  private readonly client = inject(EnrolmentsClient);
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  /** The students and classes the enrolments screen has read. */
  protected readonly lookups = inject(AcademicsLookups);

  protected readonly offeringLabel = offeringLabel;
  protected readonly personName = personName;
  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    studentId: ['', Validators.required],
    classOfferingId: [inject<EnrolStudentData>(MAT_DIALOG_DATA).classOfferingId, Validators.required],
  });

  protected save(): void {
    if (this.saving() || !readyToSave(this.form, this.host)) {
      return;
    }
    const value = this.form.getRawValue();
    this.saving.set(true);
    this.errors.set([]);
    this.client.enrolStudent(new EnrolStudentCommand(value)).subscribe({
      next: () => {
        this.toast.success($localize`:@@academics.enrolled:Student enrolled.`);
        this.dialogRef.close(value.classOfferingId);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
