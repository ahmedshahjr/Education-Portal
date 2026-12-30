import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import { CancelSubstituteCommand, ISubstitutionPeriodDto, SubstitutesClient } from '../../web-api-client';
import { CANCEL_REASON_MAX_LENGTH, lessonName } from './substitutes.logic';

/** Cancels the substitute of a lesson with a reason; the lesson is uncovered again. Closes with true when it is cancelled. */
@Component({
  selector: 'app-cancel-substitute-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatInputModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './cancel-substitute.dialog.html',
})
export class CancelSubstituteDialog {
  protected readonly lesson = inject<ISubstitutionPeriodDto>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<CancelSubstituteDialog, boolean>>(MatDialogRef);
  private readonly client = inject(SubstitutesClient);
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly lessonName = lessonName;
  protected readonly reasonMax = CANCEL_REASON_MAX_LENGTH;
  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    reason: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(CANCEL_REASON_MAX_LENGTH)]],
  });

  protected save(): void {
    if (this.saving() || !readyToSave(this.form, this.host)) {
      return;
    }
    const command = new CancelSubstituteCommand({ reason: this.form.getRawValue().reason.trim() });
    const request = this.client.cancel(this.lesson.assignmentId ?? '', command);
    this.saving.set(true);
    this.errors.set([]);
    request.subscribe({
      next: () => {
        this.toast.success($localize`:@@substitutes.cancelled:Substitute cancelled. The lesson is uncovered again.`);
        this.dialogRef.close(true);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
