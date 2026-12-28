import { ChangeDetectionStrategy, Component, effect, inject, input, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { problemMessages } from '../../../core/http/problem-details';
import { CreatePersonLoginCommand, UserDetailsClient } from '../../../web-api-client';

/**
 * Gives an admitted student a login (EDP-64): an email and a one-time password the student replaces on first sign-in. The
 * rules mirror CreatePersonLoginCommandValidator; the server stays the authority and refuses a second login.
 */
@Component({
  selector: 'app-student-login',
  imports: [ReactiveFormsModule, MatButtonModule, MatFormFieldModule, MatInputModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './student-login.component.html',
})
export class StudentLoginComponent {
  private readonly client = inject(UserDetailsClient);

  readonly studentId = input.required<string>();

  protected readonly form = inject(FormBuilder).nonNullable.group({
    email: ['', [Validators.required, Validators.email, Validators.maxLength(256)]],
    oneTimePassword: ['', [Validators.required, Validators.minLength(15), Validators.maxLength(128)]],
  });
  protected readonly saving = signal(false);
  protected readonly created = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  constructor() {
    // Another student starts with an empty form.
    effect(() => {
      this.studentId();
      this.form.reset();
      this.created.set(false);
      this.errors.set([]);
      this.saving.set(false);
    });
  }

  protected create(): void {
    if (this.form.invalid || this.saving()) {
      this.form.markAllAsTouched();
      return;
    }
    const studentId = this.studentId();
    this.saving.set(true);
    this.errors.set([]);
    this.created.set(false);
    this.client.createPersonLogin(studentId, new CreatePersonLoginCommand({ ...this.form.getRawValue(), personId: studentId })).subscribe({
      next: () => {
        if (this.studentId() === studentId) {
          this.saving.set(false);
          this.form.reset();
          this.created.set(true);
        }
      },
      error: (error: unknown) => {
        if (this.studentId() === studentId) {
          this.saving.set(false);
          this.errors.set(problemMessages(error));
        }
      },
    });
  }
}
