import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { ConfirmationService } from '../../shared/components/confirm-dialog/confirmation.service';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import { ChangeStudentStatusCommand, StudentLeavingBlockersDto, StudentProfileDto, StudentsClient, StudentStatus } from '../../web-api-client';
import { fromApiDate } from '../academic-calendar/academic-calendar.logic';
import { fullName, hasLeftSchool, studentStatusLabel } from './student-labels';

/** The longest reason of a status change the server accepts (StudentStatusChange.ReasonMaxLength), repeated here for the form. */
const STATUS_REASON_MAX_LENGTH = 500;

export interface StudentStatusChangeData {
  readonly profile: StudentProfileDto;
  /** The statuses the server allows from the present one, and the one the form starts with. */
  readonly targets: readonly StudentStatus[];
  readonly status: StudentStatus;
  /** What the student still has to clear before leaving; null when it could not be read. */
  readonly clearance: StudentLeavingBlockersDto | null;
}

/**
 * Changes a student's status (EDP-30). The form repeats the server's rules: a reason, a day not before the admission and nothing
 * left to clear. A student who leaves cannot come back to the record, so that change asks first.
 */
@Component({
  selector: 'app-student-status-change-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatDatepickerModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './student-status-change.dialog.html',
})
export class StudentStatusChangeDialog {
  protected readonly data = inject<StudentStatusChangeData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<StudentStatusChangeDialog, boolean>>(MatDialogRef);
  private readonly client = inject(StudentsClient);
  private readonly confirmation = inject(ConfirmationService);
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly studentName = fullName(this.data.profile.firstName, this.data.profile.middleName, this.data.profile.lastName);
  protected readonly reasonMax = STATUS_REASON_MAX_LENGTH;
  protected readonly statusLabel = studentStatusLabel;
  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly form = inject(FormBuilder).nonNullable.group({
    status: [this.data.status, Validators.required],
    reason: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(STATUS_REASON_MAX_LENGTH)]],
    effectiveDate: [null as Date | null, [Validators.required, (control: AbstractControl) => this.notBeforeAdmission(control)]],
  });

  protected save(): void {
    if (this.saving() || !readyToSave(this.form, this.host)) {
      return;
    }
    const { status } = this.form.getRawValue();
    const leaves = hasLeftSchool(status);
    if (leaves && this.data.clearance && !this.data.clearance.canLeave) {
      this.errors.set([$localize`:@@students.leavingBlocked:This student cannot leave yet. Clear the library books, school assets and fees first.`]);
      return;
    }
    if (!leaves) {
      this.send();
      return;
    }
    this.confirmation
      .ask({
        kind: 'warning',
        title: $localize`:@@students.leaveTitle:Let this student leave the school?`,
        item: `${this.studentName} · ${studentStatusLabel(status)}`,
        message: $localize`:@@students.leaveMessage:The record is kept, but the status cannot be changed again.`,
        confirmLabel: $localize`:@@students.changeStatus:Change status`,
      })
      .subscribe((confirmed) => {
        if (confirmed) {
          this.send();
        }
      });
  }

  private send(): void {
    const studentId = this.data.profile.id;
    const { status, reason, effectiveDate } = this.form.getRawValue();
    this.saving.set(true);
    this.errors.set([]);
    this.client
      .changeStatus(studentId, new ChangeStudentStatusCommand({ studentId, status, reason: reason.trim(), effectiveDate: effectiveDate ?? undefined }))
      .subscribe({
        next: (result) => {
          this.toast.success(
            result.transferCertificateNumber
              ? $localize`:@@students.leftWithCertificate:Student left. Transfer Certificate ${result.transferCertificateNumber}:certificate: issued.`
              : $localize`:@@students.statusSaved:Status changed.`,
          );
          this.dialogRef.close(true);
        },
        error: (error: unknown) => {
          this.saving.set(false);
          this.errors.set(problemMessages(error));
        },
      });
  }

  private notBeforeAdmission(control: AbstractControl<Date | null>): ValidationErrors | null {
    return control.value && control.value < fromApiDate(this.data.profile.admissionDate) ? { beforeAdmission: true } : null;
  }
}
