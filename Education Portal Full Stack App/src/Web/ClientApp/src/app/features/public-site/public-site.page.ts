import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatSelectModule } from '@angular/material/select';
import { RouterLink } from '@angular/router';
import { problemMessages } from '../../core/http/problem-details';
import { FormInputComponent } from '../../shared/components/form-input/form-input.component';
import { LanguageMenuComponent } from '../../shared/components/language-menu/language-menu.component';
import { emailValidator, EMAIL_MAX_LENGTH } from '../../shared/validation/email-validators';
import { PHONE_MAX_LENGTH, phoneValidator } from '../../shared/validation/contact-validators';
import { ClassLevel, PublicSiteClient, SubmitPublicEnquiryCommand } from '../../web-api-client';
import {
  admissionStatusLabel,
  classLevelLabel,
  CLASS_LEVELS,
  curriculumLabel,
  facilityLabel,
  genderPolicyLabel,
} from '../school-page/school-page.labels';
import { PublicSiteStore } from './public-site.store';

/**
 * The school's public microsite on its own domain, for anonymous visitors. It shows only what the school published and
 * an "Apply now" form. The server checks every field again and refuses the form without consent (SEC-INPUT-01).
 */
@Component({
  selector: 'app-public-site-page',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    MatButtonModule,
    MatCardModule,
    MatCheckboxModule,
    MatSelectModule,
    FormInputComponent,
    LanguageMenuComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './public-site.page.html',
  styleUrl: './public-site.page.scss',
})
export class PublicSitePage {
  private readonly client = inject(PublicSiteClient);
  protected readonly store = inject(PublicSiteStore);

  protected readonly levels = CLASS_LEVELS;
  protected readonly curriculumLabel = curriculumLabel;
  protected readonly facilityLabel = facilityLabel;
  protected readonly genderPolicyLabel = genderPolicyLabel;
  protected readonly classLevelLabel = classLevelLabel;
  protected readonly admissionStatusLabel = admissionStatusLabel;

  protected readonly form = inject(FormBuilder).nonNullable.group({
    campusId: ['', [Validators.required]],
    level: [null as ClassLevel | null],
    childName: ['', [Validators.required, Validators.maxLength(100)]],
    parentName: ['', [Validators.required, Validators.maxLength(100)]],
    phone: ['', [Validators.required, Validators.maxLength(PHONE_MAX_LENGTH), phoneValidator]],
    email: ['', [Validators.maxLength(EMAIL_MAX_LENGTH), emailValidator]],
    message: ['', [Validators.maxLength(1000)]],
    consent: [false, [Validators.requiredTrue]],
  });

  protected readonly error = signal<string | null>(null);
  protected readonly busy = signal(false);
  protected readonly reference = signal<string | null>(null);

  protected campusName(campusId: string): string {
    return this.store.site()?.campuses.find((campus) => campus.id === campusId)?.name ?? '';
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    const command = new SubmitPublicEnquiryCommand({
      campusId: value.campusId,
      // NSwag types an optional enum in the command as its own class; the value is the same enum name.
      level: (value.level ?? undefined) as unknown as SubmitPublicEnquiryCommand['level'],
      childName: value.childName,
      parentName: value.parentName,
      phone: value.phone,
      email: value.email.trim() || undefined,
      message: value.message.trim() || undefined,
      consentAccepted: value.consent,
    });

    this.error.set(null);
    this.busy.set(true);
    this.client.submitEnquiry(command).subscribe({
      next: (reference) => {
        this.busy.set(false);
        this.reference.set(reference);
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.error.set(problemMessages(error)[0] ?? null);
      },
    });
  }
}
