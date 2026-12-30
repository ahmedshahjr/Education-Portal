import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { problemMessages } from '../../../core/http/problem-details';
import { readyToSave } from '../../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../../shared/components/entity-form/form-dialog.component';
import { CreatePersonLoginCommand, UserDetailsClient } from '../../../web-api-client';

export interface StudentLoginData {
  readonly studentId: string;
}

/**
 * Gives an admitted student a login (EDP-64): an email and a one-time password the student replaces on first sign-in. The
 * rules mirror CreatePersonLoginCommandValidator; the server stays the authority and refuses a second login.
 */
@Component({
  selector: 'app-student-login-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatInputModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './student-login.dialog.html',
})
export class StudentLoginDialog {
  private readonly personId = inject<StudentLoginData>(MAT_DIALOG_DATA).studentId;
  private readonly dialogRef = inject<MatDialogRef<StudentLoginDialog, boolean>>(MatDialogRef);
  private readonly client = inject(UserDetailsClient);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly form = inject(FormBuilder).nonNullable.group({
    email: ['', [Validators.required, Validators.email, Validators.maxLength(256)]],
    oneTimePassword: ['', [Validators.required, Validators.minLength(15), Validators.maxLength(128)]],
  });

  protected save(): void {
    if (this.saving() || !readyToSave(this.form, this.host)) {
      return;
    }
    this.saving.set(true);
    this.errors.set([]);
    this.client.createPersonLogin(this.personId, new CreatePersonLoginCommand({ ...this.form.getRawValue(), personId: this.personId })).subscribe({
      next: () => this.dialogRef.close(true),
      error: (error: unknown) => {
        this.saving.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
