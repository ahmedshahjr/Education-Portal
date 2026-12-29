import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { RouterLink } from '@angular/router';
import { BrandingService } from '../../core/branding/branding.service';
import { problemMessages } from '../../core/http/problem-details';
import { AbstractControl, ValidationErrors } from '@angular/forms';
import { FormInputComponent } from '../../shared/components/form-input/form-input.component';
import { LanguageMenuComponent } from '../../shared/components/language-menu/language-menu.component';
import { emailValidator, EMAIL_MAX_LENGTH } from '../../shared/validation/email-validators';
import { PHONE_MAX_LENGTH, phoneValidator } from '../../shared/validation/contact-validators';
import { ageOn } from '../../shared/validation/date-validators';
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

/** The youngest and oldest a child can be when the form is sent (the server's ChildAge rule, AdmissionEnquiry). */
export const CHILD_MIN_AGE = 3;
export const CHILD_MAX_AGE = 30;

/** The child must be 3 to 30 years old on the day the form is sent. A blank date is left to `required`. */
export function childAgeValidator(control: AbstractControl): ValidationErrors | null {
  const dateOfBirth = control.value as Date | null;
  if (!dateOfBirth) {
    return null;
  }
  const age = ageOn(dateOfBirth, new Date());
  return age < CHILD_MIN_AGE || age > CHILD_MAX_AGE ? { childAge: true } : null;
}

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
    MatDatepickerModule,
    MatInputModule,
    MatSelectModule,
    FormInputComponent,
    LanguageMenuComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  providers: [provideNativeDateAdapter()],
  templateUrl: './public-site.page.html',
  styleUrl: './public-site.page.scss',
})
export class PublicSitePage {
  private readonly client = inject(PublicSiteClient);
  protected readonly store = inject(PublicSiteStore);
  protected readonly branding = inject(BrandingService);

  protected readonly levels = CLASS_LEVELS;
  protected readonly today = new Date();
  protected readonly curriculumLabel = curriculumLabel;
  protected readonly facilityLabel = facilityLabel;
  protected readonly genderPolicyLabel = genderPolicyLabel;
  protected readonly classLevelLabel = classLevelLabel;
  protected readonly admissionStatusLabel = admissionStatusLabel;
  /** The text alternative of a gallery photo that has no caption. */
  protected readonly photoAltText = $localize`:@@publicSite.photoAlt:School photo`;

  /** The address of a gallery photo's image: the anonymous public photo route, on the same domain as the page. */
  protected photoUrl(id: string): string {
    return `/api/PublicSite/photos/${id}`;
  }

  protected readonly form = inject(FormBuilder).nonNullable.group({
    campusId: ['', [Validators.required]],
    level: [null as ClassLevel | null],
    childName: ['', [Validators.required, Validators.maxLength(100)]],
    dateOfBirth: [null as Date | null, [Validators.required, childAgeValidator]],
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
      dateOfBirth: value.dateOfBirth ?? undefined,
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
