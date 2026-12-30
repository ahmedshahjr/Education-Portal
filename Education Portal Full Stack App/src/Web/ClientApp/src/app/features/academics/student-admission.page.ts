import { ChangeDetectionStrategy, Component, ElementRef, inject, signal, viewChild } from '@angular/core';
import { AbstractControl, FormBuilder, FormGroupDirective, ReactiveFormsModule, ValidationErrors, ValidatorFn, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { Router } from '@angular/router';
import { problemMessages } from '../../core/http/problem-details';
import { MODULE_CODES } from '../../core/modules/modules.service';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormPageComponent } from '../../shared/components/entity-form/form-page.component';
import { FormSectionComponent } from '../../shared/components/entity-form/form-section.component';
import { HasUnsavedChanges } from '../../shared/components/entity-form/unsaved-changes.guard';
import { HasRightDirective } from '../../shared/directives/has-right.directive';
import { ToastService } from '../../shared/services/toast.service';
import { ageOn, dayNumber } from '../../shared/validation/date-validators';
import { phoneValidator } from '../../shared/validation/contact-validators';
import { identityNumberValidator } from '../../shared/validation/identity-number-validators';
import { RegionalIdentityFieldsComponent } from '../../shared/components/regional-identity-fields/regional-identity-fields.component';
import { AccessRight, CountryPacksClient, CreateStudentAdmissionCommand, Gender, IdentityDocumentType, StudentAdmissionsClient } from '../../web-api-client';

/** The youngest and oldest a student can be on the admission date (StudentProfile.MinimumAgeYears and MaximumAgeYears). */
export const MIN_STUDENT_AGE = 3;
export const MAX_STUDENT_AGE = 30;

/** The admission date may be this many days after today (StudentProfile.MaximumAdmissionDaysAhead). */
const MAX_ADMISSION_DAYS_AHEAD = 366;

/**
 * The date rules the server applies to a student (StudentProfile and the admission command): the birth date is not in the
 * future, the admission date is not before the birth date nor more than 366 days ahead, and the student is 3 to 30 years old
 * on the admission date. The errors are on the group, so the admission date field can show them.
 */
export function studentDatesValidator(today: Date): ValidatorFn {
  return (group: AbstractControl): ValidationErrors | null => {
    const birth = group.get('dateOfBirth')?.value as Date | null;
    const admission = group.get('admissionDate')?.value as Date | null;
    const errors: Record<string, true> = {};
    if (birth && dayNumber(birth) > dayNumber(today)) {
      errors['birthInFuture'] = true;
    }
    if (admission && birth && dayNumber(admission) < dayNumber(birth)) {
      errors['admissionBeforeBirth'] = true;
    }
    if (admission && dayNumber(admission) > dayNumber(today) + MAX_ADMISSION_DAYS_AHEAD) {
      errors['admissionTooFar'] = true;
    }
    if (admission && birth && dayNumber(birth) <= dayNumber(admission)) {
      const age = ageOn(birth, admission);
      if (age < MIN_STUDENT_AGE || age > MAX_STUDENT_AGE) {
        errors['ageOutOfRange'] = true;
      }
    }
    return Object.keys(errors).length > 0 ? errors : null;
  };
}

/** The limits the server checks (StudentProfile), repeated here so the form says what is wrong before it is sent. */
export const NAME_MAX_LENGTH = 100;
export const FATHER_NAME_MAX_LENGTH = 100;
export const NATIONALITY_MAX_LENGTH = 60;
export const ADDRESS_MAX_LENGTH = 300;
export const CITY_MAX_LENGTH = 100;
export const CLASS_MAX_LENGTH = 50;
export const PREVIOUS_SCHOOL_MAX_LENGTH = 200;

/** The label of a gender, in the page's language. */
export function genderLabel(gender: Gender): string {
  switch (gender) {
    case Gender.Male:
      return $localize`:@@admission.genderMale:Male`;
    case Gender.Female:
      return $localize`:@@admission.genderFemale:Female`;
    case Gender.Other:
      return $localize`:@@admission.genderOther:Other`;
  }
}

/**
 * Admits a new student (Students module): the child's details, the guardian's phone and the class applied for. Saving creates the
 * student's record; the server checks every field again, including the child's age on the admission date.
 */
@Component({
  selector: 'app-student-admission-page',
  imports: [
    ReactiveFormsModule,
    FormPageComponent,
    FormSectionComponent,
    HasRightDirective,
    MatButtonModule,
    MatDatepickerModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    RegionalIdentityFieldsComponent,
  ],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './student-admission.page.html',
  styleUrl: './academics.css',
})
export class StudentAdmissionPage implements HasUnsavedChanges {
  private readonly client = inject(StudentAdmissionsClient);
  private readonly packs = inject(CountryPacksClient);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly formDirective = viewChild.required(FormGroupDirective);

  protected readonly genders = Object.values(Gender);
  protected readonly genderLabel = genderLabel;
  protected readonly today = new Date();

  protected readonly form = inject(FormBuilder).group({
    firstName: ['', [Validators.required, Validators.maxLength(NAME_MAX_LENGTH)]],
    middleName: ['', Validators.maxLength(NAME_MAX_LENGTH)],
    lastName: ['', [Validators.required, Validators.maxLength(NAME_MAX_LENGTH)]],
    gender: [null as Gender | null, Validators.required],
    dateOfBirth: [null as Date | null, Validators.required],
    phone: ['', [phoneValidator]],
    fatherName: ['', [Validators.required, Validators.maxLength(FATHER_NAME_MAX_LENGTH)]],
    guardianPhone: ['', [Validators.required, phoneValidator]],
    nationality: ['', [Validators.required, Validators.maxLength(NATIONALITY_MAX_LENGTH)]],
    address: ['', [Validators.required, Validators.maxLength(ADDRESS_MAX_LENGTH)]],
    city: ['', [Validators.required, Validators.maxLength(CITY_MAX_LENGTH)]],
    classApplied: ['', [Validators.required, Validators.maxLength(CLASS_MAX_LENGTH)]],
    previousSchool: ['', Validators.maxLength(PREVIOUS_SCHOOL_MAX_LENGTH)],
    admissionDate: [new Date() as Date | null, Validators.required],
    identityDocument: [null as IdentityDocumentType | null],
    identityNumber: ['', [identityNumberValidator(null)]],
  }, { validators: [studentDatesValidator(new Date())] });

  /** The identity documents the school's country pack asks for; empty when the pack asks for none (EDP-27). */
  protected readonly documents = signal<readonly IdentityDocumentType[]>([]);

  protected readonly minAge = MIN_STUDENT_AGE;
  protected readonly maxAge = MAX_STUDENT_AGE;

  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  /** The masked identity number of the student just admitted, when a number was given (EDP-27). Never the full number. */
  protected readonly identityOnFile = signal<string | null>(null);
  /** The admitted student's id, for the reveal action (EDP-27). */
  protected readonly lastAdmittedId = signal<string | null>(null);
  /** The full number, once revealed on request. Cleared on hide and on the next save. */
  protected readonly revealedNumber = signal<string | null>(null);
  protected readonly revealing = signal(false);
  /** The rights the reveal action needs, for the template's *appHasRight (display only; the server checks again). */
  protected readonly moduleStudents = MODULE_CODES.students;
  protected readonly rightUnmask = AccessRight.Unmask;

  constructor() {
    this.packs.getCurrentSchoolCountryPack().subscribe({
      next: (pack) => this.documents.set(pack?.identityDocuments ?? []),
      error: (error: unknown) => this.errors.set(problemMessages(error)),
    });
  }

  hasUnsavedChanges(): boolean {
    return this.form.dirty;
  }

  protected back(): void {
    void this.router.navigate(['/students']);
  }

  protected save(): void {
    if (this.busy() || !readyToSave(this.form, this.host)) {
      return;
    }

    const value = this.form.getRawValue();
    const command = new CreateStudentAdmissionCommand({
      firstName: value.firstName?.trim() ?? '',
      middleName: value.middleName?.trim() || undefined,
      lastName: value.lastName?.trim() ?? '',
      phone: value.phone?.trim() || undefined,
      dateOfBirth: value.dateOfBirth ?? undefined,
      gender: value.gender ?? undefined,
      fatherName: value.fatherName?.trim() ?? '',
      nationality: value.nationality?.trim() ?? '',
      address: value.address?.trim() ?? '',
      city: value.city?.trim() ?? '',
      classApplied: value.classApplied?.trim() ?? '',
      previousSchool: value.previousSchool?.trim() || undefined,
      guardianPhone: value.guardianPhone?.trim() ?? '',
      admissionDate: value.admissionDate ?? undefined,
      identityDocument: value.identityDocument ?? undefined,
      identityNumber: value.identityNumber?.trim() || undefined,
    });

    this.busy.set(true);
    this.errors.set([]);
    this.identityOnFile.set(null);
    this.revealedNumber.set(null);
    this.lastAdmittedId.set(null);
    this.client.createStudentAdmission(command).subscribe({
      next: (id) => {
        this.busy.set(false);
        this.toast.success($localize`:@@admission.saved:Student admitted.`);
        // Resets the submitted state too, so the empty form for the next student shows no errors.
        this.formDirective().resetForm({ admissionDate: new Date() });
        this.host.scrollIntoView?.({ block: 'start' });
        this.showMaskedIdentity(id);
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
        this.host.scrollIntoView?.({ block: 'start' });
      },
    });
  }

  /**
   * Reads the admitted student back to show the masked identity number. The read needs the Students View right; a user who
   * only has Create still gets the saved admission, just without the masked number, so a refused read is not an error here.
   */
  private showMaskedIdentity(id: string | null | undefined): void {
    if (!id) {
      return;
    }
    this.lastAdmittedId.set(id);
    this.client.getStudentAdmission(id).subscribe({
      next: (admission) => this.identityOnFile.set(admission.identityNumberMasked ?? null),
      error: () => this.identityOnFile.set(null),
    });
  }

  /** Shows the full identity number, or hides it again. The server audits every reveal; the number is never logged here. */
  protected toggleIdentityNumber(): void {
    if (this.revealedNumber() !== null) {
      this.revealedNumber.set(null);
      return;
    }
    const id = this.lastAdmittedId();
    if (id === null || this.revealing()) {
      return;
    }
    this.revealing.set(true);
    this.client.unmaskStudentIdentityNumber(id).subscribe({
      next: (number) => {
        this.revealedNumber.set(number);
        this.revealing.set(false);
      },
      error: (error: unknown) => {
        this.revealing.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
