import { ChangeDetectionStrategy, Component, computed, ElementRef, inject, input, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { Router } from '@angular/router';
import { problemMessages } from '../../../core/http/problem-details';
import { MODULE_CODES } from '../../../core/modules/modules.service';
import { RightsService } from '../../../core/rights/rights.service';
import { readyToSave } from '../../../shared/components/entity-form/form-checks';
import { FormPageComponent } from '../../../shared/components/entity-form/form-page.component';
import { FormSectionComponent } from '../../../shared/components/entity-form/form-section.component';
import { HasUnsavedChanges } from '../../../shared/components/entity-form/unsaved-changes.guard';
import { BreadcrumbItem } from '../../../shared/models/navigation.models';
import { ToastService } from '../../../shared/services/toast.service';
import { phoneValidator } from '../../../shared/validation/contact-validators';
import { AccessRight, Gender, StudentProfileDto, StudentsClient, UpdateStudentProfileCommand } from '../../../web-api-client';
import { fromApiDate } from '../../academic-calendar/academic-calendar.logic';
import { fullName } from '../../student-profile/student-labels';

/** The longest values the server accepts (UserDetails and StudentProfile), repeated here for the form. */
const PROFILE_MAX = { name: 100, fatherName: 100, nationality: 60, address: 300, city: 100, previousSchool: 200 } as const;

/** Text the server requires: something other than spaces. */
const requiredText = (max: number) => [Validators.required, Validators.pattern(/\S/), Validators.maxLength(max)];

/**
 * Corrects a student's name and admission form (EDP-30). The server checks the Students Edit right on the student's campuses,
 * the Approve right for a new date of birth, and the data lock.
 */
@Component({
  selector: 'app-student-profile-edit-page',
  imports: [ReactiveFormsModule, FormPageComponent, FormSectionComponent, MatDatepickerModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './student-profile-edit.page.html',
})
export class StudentProfileEditPage implements OnInit, HasUnsavedChanges {
  private readonly client = inject(StudentsClient);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  /** The student's public id, from the route. */
  readonly id = input.required<string>();

  protected readonly profile = signal<StudentProfileDto | null>(null);
  protected readonly subtitle = computed(() => {
    const p = this.profile();
    return p ? fullName(p.firstName, p.middleName, p.lastName) : '';
  });
  protected readonly breadcrumbs: readonly BreadcrumbItem[] = [
    { label: $localize`:@@students.title:Students`, route: '/students' },
    { label: $localize`:@@students.editTitle:Edit student details` },
  ];
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly max = PROFILE_MAX;
  protected readonly genderOptions: readonly { value: Gender; label: string }[] = [
    { value: Gender.Female, label: $localize`:@@students.genderFemale:Female` },
    { value: Gender.Male, label: $localize`:@@students.genderMale:Male` },
    { value: Gender.Other, label: $localize`:@@students.genderOther:Other` },
  ];
  protected readonly today = new Date();

  /** The date of birth is restricted: only a user with the Students Approve right may change it. */
  protected readonly canChangeBirthDate = inject(RightsService).can(MODULE_CODES.students, AccessRight.Approve);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    firstName: ['', requiredText(PROFILE_MAX.name)],
    middleName: ['', Validators.maxLength(PROFILE_MAX.name)],
    lastName: ['', requiredText(PROFILE_MAX.name)],
    phone: ['', phoneValidator],
    dateOfBirth: [null as Date | null, Validators.required],
    gender: [Gender.Female as Gender, Validators.required],
    fatherName: ['', requiredText(PROFILE_MAX.fatherName)],
    nationality: ['', requiredText(PROFILE_MAX.nationality)],
    address: ['', requiredText(PROFILE_MAX.address)],
    city: ['', requiredText(PROFILE_MAX.city)],
    previousSchool: ['', Validators.maxLength(PROFILE_MAX.previousSchool)],
    guardianPhone: ['', [Validators.required, phoneValidator]],
  });

  ngOnInit(): void {
    if (!this.canChangeBirthDate) {
      this.form.controls.dateOfBirth.disable();
    }
    this.client.getProfile(this.id()).subscribe({
      next: (profile) => this.fill(profile),
      error: (error: unknown) => this.errors.set(problemMessages(error)),
    });
  }

  hasUnsavedChanges(): boolean {
    return this.form.dirty;
  }

  protected back(): void {
    void this.router.navigate(['/students', this.id()]);
  }

  private fill(p: StudentProfileDto): void {
    this.form.reset({
      firstName: p.firstName,
      middleName: p.middleName ?? '',
      lastName: p.lastName,
      phone: p.phone ?? '',
      dateOfBirth: fromApiDate(p.dateOfBirth),
      gender: p.gender,
      fatherName: p.fatherName,
      nationality: p.nationality,
      address: p.address,
      city: p.city,
      previousSchool: p.previousSchool ?? '',
      guardianPhone: p.guardianPhone,
    });
    this.profile.set(p);
  }

  protected save(): void {
    if (this.busy() || !this.profile() || !readyToSave(this.form, this.host)) {
      return;
    }
    const value = this.form.getRawValue();
    const id = this.id();
    this.busy.set(true);
    this.errors.set([]);
    this.client
      .updateProfile(
        id,
        new UpdateStudentProfileCommand({
          studentId: id,
          firstName: value.firstName.trim(),
          middleName: value.middleName.trim() || undefined,
          lastName: value.lastName.trim(),
          phone: value.phone.trim() || undefined,
          dateOfBirth: value.dateOfBirth!,
          gender: value.gender,
          fatherName: value.fatherName.trim(),
          nationality: value.nationality.trim(),
          address: value.address.trim(),
          city: value.city.trim(),
          previousSchool: value.previousSchool.trim() || undefined,
          guardianPhone: value.guardianPhone.trim(),
        }),
      )
      .subscribe({
        next: () => {
          this.form.markAsPristine();
          this.toast.success($localize`:@@students.profileSaved:The profile has been saved.`);
          this.back();
        },
        error: (error: unknown) => {
          this.busy.set(false);
          this.errors.set(problemMessages(error));
          this.host.scrollIntoView?.({ block: 'start' });
        },
      });
  }
}
