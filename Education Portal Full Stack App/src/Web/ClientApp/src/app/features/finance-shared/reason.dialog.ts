import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { Observable } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';

/** One step on a money record that the server accepts only with a reason: a void, a waiver, a reversal or a decision. */
export interface ReasonDialogData {
  readonly title: string;
  /** The record the step acts on, such as an invoice number, so the user sees which one it is. */
  readonly item: string;
  /** The server's limit for this step's reason. */
  readonly maxLength: number;
  readonly send: (reason: string) => Observable<unknown>;
  /** What the user is told once the server has accepted the step. */
  readonly done: string;
}

/** Asks for the reason of one step and sends it. It closes with true once saved; a refusal is shown and the reason is kept. */
@Component({
  selector: 'app-reason-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatInputModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './reason.dialog.html',
})
export class ReasonDialog {
  protected readonly data = inject<ReasonDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<ReasonDialog, boolean>>(MatDialogRef);
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    reason: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(this.data.maxLength)]],
  });

  protected save(): void {
    if (this.saving() || !readyToSave(this.form, this.host)) {
      return;
    }
    this.saving.set(true);
    this.errors.set([]);
    this.data.send(this.form.getRawValue().reason.trim()).subscribe({
      next: () => {
        this.toast.success(this.data.done);
        this.dialogRef.close(true);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
