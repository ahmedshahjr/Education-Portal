import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import { AssignmentDto, AssignmentsClient } from '../../web-api-client';
import {
  buildUpdateCommand,
  dueNotBeforePublishedValidator,
  HOMEWORK_INSTRUCTIONS_MAX_LENGTH,
  HOMEWORK_TITLE_MAX_LENGTH,
  toDateTimeLocal,
} from './homework-assignments.logic';

/** Edits the title, instructions and due time of one published homework. Closes with true when it is saved. */
@Component({
  selector: 'app-homework-edit-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatInputModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './homework-edit.dialog.html',
})
export class HomeworkEditDialog {
  private readonly assignment = inject<AssignmentDto>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<HomeworkEditDialog, boolean>>(MatDialogRef);
  private readonly assignments = inject(AssignmentsClient);
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly titleMax = HOMEWORK_TITLE_MAX_LENGTH;
  protected readonly instructionsMax = HOMEWORK_INSTRUCTIONS_MAX_LENGTH;
  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    title: [this.assignment.title, [Validators.required, Validators.maxLength(HOMEWORK_TITLE_MAX_LENGTH)]],
    instructions: [this.assignment.instructions ?? '', Validators.maxLength(HOMEWORK_INSTRUCTIONS_MAX_LENGTH)],
    dueAt: [toDateTimeLocal(this.assignment.dueAt), [Validators.required, dueNotBeforePublishedValidator(() => this.assignment.publishedAt)]],
  });

  protected save(): void {
    if (this.saving() || !readyToSave(this.form, this.host)) {
      return;
    }
    this.saving.set(true);
    this.errors.set([]);
    this.assignments.updateAssignment(buildUpdateCommand(this.assignment.id, this.form.getRawValue())).subscribe({
      next: () => {
        this.toast.success($localize`:@@homework.updated:Homework updated.`);
        this.dialogRef.close(true);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
