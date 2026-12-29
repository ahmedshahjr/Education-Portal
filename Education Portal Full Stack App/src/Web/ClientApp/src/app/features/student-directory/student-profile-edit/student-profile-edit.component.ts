import { ChangeDetectionStrategy, Component, computed, inject, input, output, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../../core/http/problem-details';
import { MODULE_CODES } from '../../../core/modules/modules.service';
import { RightsService } from '../../../core/rights/rights.service';
import { ToastService } from '../../../shared/services/toast.service';
import { phoneValidator } from '../../../shared/validation/contact-validators';
import { AccessRight, Gender, StudentProfileDto, StudentsClient, UpdateStudentProfileCommand } from '../../../web-api-client';
import { fromApiDate } from '../../academic-calendar/academic-calendar.logic';

/** The longest values the server accepts (UserDetails and StudentProfile), repeated here for the form. */
export const PROFILE_MAX = { name: 100, fatherName: 100, nationality: 60, address: 300, city: 100, previousSchool: 200 } as const;

/** Text the server requires: something other than spaces. */
const requiredText = (max: number) => [Validators.required, Validators.pattern(/\S/), Validators.maxLength(max)];

/**
 * Corrects a student's name and admission form (EDP-30). The server checks the Students Edit right on the student's campuses,
 * the Approve right for a new date of birth, and the data lock.
 */
@Component({
  selector: 'app-student-profile-edit',
  imports: [ReactiveFormsModule, MatButtonModule, MatDatepickerModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './student-profile-edit.component.html',
  styleUrl: './student-profile-edit.component.css',
})
export class StudentProfileEditComponent {
  private readonly client = inject(StudentsClient);
  private readonly toast = inject(ToastService);
  private readonly rights = inject(RightsService);

  readonly profile = input.required<StudentProfileDto>();
  /** Emitted after the profile is saved, so the parent reloads it. */
  readonly saved = output<void>();

  protected readonly editing = signal(false);
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly max = PROFILE_MAX;
  protected readonly genderOptions: readonly { value: Gender; label: string }[] = [
    { value: Gender.Female, label: $localize`:@@students.genderFemale:Female` },
    { value: Gender.Male, label: $localize`:@@students.genderMale:Male` },
    { value: Gender.Other, label: $localize`:@@students.genderOther:Other` },
  ];
  protected readonly today = new Date();

  protected readonly canEdit = computed(() => this.rights.can(MODULE_CODES.students, AccessRight.Edit));
  /** The date of birth is restricted: only a user with the Students Approve right may change it. */
  protected readonly canChangeBirthDate = computed(() => this.rights.can(MODULE_CODES.students, AccessRight.Approve));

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

  protected start(): void {
    const p = this.profile();
    this.errors.set([]);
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
    if (this.canChangeBirthDate()) {
      this.form.controls.dateOfBirth.enable();
    } else {
      this.form.controls.dateOfBirth.disable();
    }
    this.editing.set(true);
  }

  protected cancel(): void {
    this.editing.set(false);
  }

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const value = this.form.getRawValue();
    const id = this.profile().id;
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
          this.busy.set(false);
          this.editing.set(false);
          this.toast.success($localize`:@@students.profileSaved:The profile has been saved.`);
          this.saved.emit();
        },
        error: (err) => {
          this.busy.set(false);
          this.errors.set(problemMessages(err));
        },
      });
  }
}
