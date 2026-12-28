import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { RouterLink } from '@angular/router';
import { problemMessages } from '../../core/http/problem-details';
import { FormInputComponent } from '../../shared/components/form-input/form-input.component';
import { LanguageMenuComponent } from '../../shared/components/language-menu/language-menu.component';
import { SchoolRequestsClient, SubmitSchoolRequestCommand } from '../../web-api-client';
import { emailValidator } from '../../shared/validation/email-validators';

/**
 * The public "request a school" form. It only sends a request: the master tenant reviews it, and nothing is created
 * for the school until then. The server checks every field again (SEC-INPUT-01).
 */
@Component({
  selector: 'app-request-school-page',
  imports: [ReactiveFormsModule, RouterLink, MatCardModule, MatButtonModule, FormInputComponent, LanguageMenuComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './request-school.page.html',
  styleUrl: './request-school.page.scss',
})
export class RequestSchoolPage {
  private readonly client = inject(SchoolRequestsClient);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    schoolName: ['', [Validators.required, Validators.maxLength(200)]],
    contactName: ['', [Validators.required, Validators.maxLength(100)]],
    contactEmail: ['', [Validators.required, emailValidator, Validators.maxLength(254)]],
  });

  protected readonly error = signal<string | null>(null);
  protected readonly busy = signal(false);
  protected readonly sent = signal(false);

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    const command = new SubmitSchoolRequestCommand({
      schoolName: value.schoolName,
      contactName: value.contactName,
      contactEmail: value.contactEmail,
    });

    this.error.set(null);
    this.busy.set(true);
    this.client.submitSchoolRequest(command).subscribe({
      next: () => {
        this.busy.set(false);
        this.sent.set(true);
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.error.set(problemMessages(error)[0] ?? null);
      },
    });
  }
}
