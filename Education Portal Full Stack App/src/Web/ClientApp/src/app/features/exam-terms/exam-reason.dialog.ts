import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { Observable } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { RETURN_REMARKS_MAX_LENGTH } from './exam-terms.logic';

export interface ExamReasonData {
  /** What the step does, such as "Take results back". */
  readonly heading: string;
  /** What happens after it. */
  readonly hint: string;
  readonly label: string;
  /** The message for an empty reason. */
  readonly required: string;
  /** Sends the step with the reason typed. */
  readonly send: (reason: string) => Observable<unknown>;
}

/**
 * Asks for the reason of a correction (EDP-36, EDP-37): sending a mark sheet back, reopening an approved one, or taking
 * published results back. The reason is required and limited as on the server. Closes with true when the step is done.
 */
@Component({
  selector: 'app-exam-reason-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatInputModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './exam-reason.dialog.html',
})
export class ExamReasonDialog {
  protected readonly data = inject<ExamReasonData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<ExamReasonDialog, boolean>>(MatDialogRef);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly reasonMax = RETURN_REMARKS_MAX_LENGTH;
  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    reason: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(RETURN_REMARKS_MAX_LENGTH)]],
  });

  protected save(): void {
    if (this.saving() || !readyToSave(this.form, this.host)) {
      return;
    }
    this.saving.set(true);
    this.errors.set([]);
    this.data.send(this.form.getRawValue().reason.trim()).subscribe({
      next: () => this.dialogRef.close(true),
      error: (error: unknown) => {
        this.saving.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
