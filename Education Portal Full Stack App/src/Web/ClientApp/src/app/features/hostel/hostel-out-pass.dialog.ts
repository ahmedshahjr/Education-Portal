import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { ToastService } from '../../shared/services/toast.service';
import { HostelClient, RequestHostelOutPassCommand, StudentGuardianDto, StudentsClient } from '../../web-api-client';
import type { HostelStudentOption } from './hostel-bed.dialog';
import { collectingGuardians, HOSTEL_OUT_PASS_REASON_MAX_LENGTH, returnsAfterLeaving } from './hostel-out-pass.logic';

export interface HostelOutPassData {
  readonly campusId: string;
  readonly students: readonly HostelStudentOption[];
}

/** Turns a `yyyy-MM-ddTHH:mm` value of the date-time input into a local date, the same wall-clock time in every time zone. */
function localDateTimeFrom(value: string): Date {
  return new Date(value);
}

/**
 * Asks for an out-pass for a boarder (EDP-72). The guardian is picked from the guardians the student's record allows to collect
 * them. The server checks the boarder's bed, the guardian's right and the module again; a refusal shows in the toast.
 */
@Component({
  selector: 'app-hostel-out-pass-dialog',
  imports: [ReactiveFormsModule, MatButtonModule, MatDialogModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './hostel-out-pass.dialog.html',
  styleUrl: './hostel-out-pass.dialog.css',
})
export class HostelOutPassDialog {
  protected readonly data = inject<HostelOutPassData>(MAT_DIALOG_DATA);
  protected readonly dialogRef = inject<MatDialogRef<HostelOutPassDialog, boolean>>(MatDialogRef);
  private readonly hostel = inject(HostelClient);
  private readonly studentsClient = inject(StudentsClient);
  private readonly toast = inject(ToastService);
  private readonly formBuilder = inject(FormBuilder);

  protected readonly reasonMaxLength = HOSTEL_OUT_PASS_REASON_MAX_LENGTH;
  protected readonly saving = signal(false);
  protected readonly guardians = signal<readonly StudentGuardianDto[]>([]);

  protected readonly form = this.formBuilder.nonNullable.group({
    studentId: ['', [Validators.required]],
    guardianId: ['', [Validators.required]],
    reason: ['', [Validators.required, Validators.maxLength(HOSTEL_OUT_PASS_REASON_MAX_LENGTH)]],
    outAt: ['', [Validators.required]],
    expectedReturnAt: ['', [Validators.required]],
  });

  /** Loads the guardians of the picked boarder, and keeps only those who may collect the boarder. */
  onStudentPicked(studentId: string): void {
    this.form.patchValue({ guardianId: '' });
    this.guardians.set([]);
    if (studentId === '') {
      return;
    }
    this.studentsClient.getProfile(studentId).subscribe({
      next: (profile) => this.guardians.set(collectingGuardians(profile.guardians ?? [])),
      error: (error: unknown) => this.toast.error(error),
    });
  }

  /** The return time must be after the time the boarder leaves. */
  get returnOrderWrong(): boolean {
    const { outAt, expectedReturnAt } = this.form.getRawValue();
    if (outAt === '' || expectedReturnAt === '') {
      return false;
    }
    return !returnsAfterLeaving(localDateTimeFrom(outAt), localDateTimeFrom(expectedReturnAt));
  }

  save(): void {
    if (this.form.invalid || this.returnOrderWrong || this.saving()) {
      this.form.markAllAsTouched();
      return;
    }
    const value = this.form.getRawValue();
    const command = new RequestHostelOutPassCommand({
      campusId: this.data.campusId,
      studentId: value.studentId,
      guardianId: value.guardianId,
      reason: value.reason.trim(),
      outAt: localDateTimeFrom(value.outAt),
      expectedReturnAt: localDateTimeFrom(value.expectedReturnAt),
    });
    this.saving.set(true);
    this.hostel.requestOutPass(undefined, command).subscribe({
      next: () => {
        this.saving.set(false);
        this.dialogRef.close(true);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.toast.error(error);
      },
    });
  }
}
