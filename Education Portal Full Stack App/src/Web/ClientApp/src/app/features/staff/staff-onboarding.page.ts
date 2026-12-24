import { ChangeDetectionStrategy, Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { classLevelLabel } from '../school-page/school-page.labels';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { ToastService } from '../../shared/services/toast.service';
import {
  CampusesClient,
  CampusDto,
  NonTeachingDepartment,
  OnboardStaffCommand,
  ShiftRoster,
  StaffContractType,
  StaffProfilesClient,
  StaffTrack,
  UserDetailsClient,
  UserDetailsDto,
  UserType,
  ClassLevel,
  TeachingSubject,
} from '../../web-api-client';
import {
  adultOnValidator,
  contractLabel,
  departmentForApi,
  departmentLabel,
  requiredOnTrack,
  shiftForApi,
  shiftLabel,
  STAFF_DESIGNATION_MAX_LENGTH,
  STAFF_QUALIFICATION_MAX_LENGTH,
  subjectLabel,
  trackLabel,
  weeklyPeriodsValidator,
} from './staff.logic';

/**
 * Onboards a teacher or other staff member on one track (EDP-52). The fields of the other track are hidden and cleared, so a
 * profile holds one track only. The server checks every rule again (age, the period cap, duplicates, campus access).
 */
@Component({
  selector: 'app-staff-onboarding-page',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatCheckboxModule,
    MatDatepickerModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    PageHeaderComponent,
  ],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './staff-onboarding.page.html',
  styleUrl: './staff.css',
})
export class StaffOnboardingPage implements OnInit {
  private readonly staff = inject(StaffProfilesClient);
  private readonly users = inject(UserDetailsClient);
  private readonly campuses = inject(CampusesClient);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);

  protected readonly today = new Date();
  protected readonly tracks = [StaffTrack.Teaching, StaffTrack.NonTeaching];
  protected readonly teachingTrack = StaffTrack.Teaching;
  protected readonly nonTeachingTrack = StaffTrack.NonTeaching;
  protected readonly contracts = Object.values(StaffContractType);
  protected readonly departments = Object.values(NonTeachingDepartment);
  protected readonly shifts = Object.values(ShiftRoster);
  protected readonly gradeLevels = Object.values(ClassLevel);
  protected readonly subjects = Object.values(TeachingSubject);
  protected readonly subjectName = subjectLabel;
  protected readonly gradeLevelName = classLevelLabel;
  protected readonly trackLabel = trackLabel;
  protected readonly contractLabel = contractLabel;
  protected readonly departmentLabel = departmentLabel;
  protected readonly shiftLabel = shiftLabel;
  protected readonly qualificationMax = STAFF_QUALIFICATION_MAX_LENGTH;
  protected readonly designationMax = STAFF_DESIGNATION_MAX_LENGTH;

  readonly form = inject(FormBuilder).group({
    person: [null as string | null, Validators.required],
    campus: [null as string | null, Validators.required],
    track: [StaffTrack.Teaching as StaffTrack, Validators.required],
    contractType: [StaffContractType.Permanent as StaffContractType, Validators.required],
    dateOfBirth: [null as Date | null, [Validators.required, adultOnValidator(this.today)]],
    joiningDate: [new Date() as Date | null, Validators.required],
    highestQualification: ['', [requiredOnTrack(StaffTrack.Teaching), Validators.maxLength(STAFF_QUALIFICATION_MAX_LENGTH)]],
    maxWeeklyPeriods: [null as number | null, [weeklyPeriodsValidator()]],
    substituteEligible: [false],
    eligibleGradeLevels: [[] as ClassLevel[]],
    subjectSpecialisations: [[] as TeachingSubject[]],
    department: [null as NonTeachingDepartment | null, [requiredOnTrack(StaffTrack.NonTeaching)]],
    designation: ['', [requiredOnTrack(StaffTrack.NonTeaching), Validators.maxLength(STAFF_DESIGNATION_MAX_LENGTH)]],
    shiftRoster: [null as ShiftRoster | null, [requiredOnTrack(StaffTrack.NonTeaching)]],
  });

  /** People of the school who can be onboarded: teachers, principals and other staff (not students or parents). */
  protected readonly people = signal<readonly UserDetailsDto[]>([]);
  protected readonly campusList = signal<readonly CampusDto[]>([]);
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  constructor() {
    this.form.controls.track.valueChanges.pipe(takeUntilDestroyed(inject(DestroyRef))).subscribe((track) => {
      this.clearOtherTrack(track);
      for (const name of ['highestQualification', 'maxWeeklyPeriods', 'department', 'designation', 'shiftRoster'] as const) {
        this.form.controls[name].updateValueAndValidity();
      }
    });
  }

  ngOnInit(): void {
    this.users.getUserDetails(undefined).subscribe({
      next: (list) => this.people.set(list.filter((p) => p.userType !== UserType.Student && p.userType !== UserType.Parent)),
      error: (error: unknown) => this.errors.set(problemMessages(error)),
    });
    this.campuses.getCampuses().subscribe({
      next: (list) => this.campusList.set(list),
      error: (error: unknown) => this.errors.set(problemMessages(error)),
    });
  }

  protected personName(person: UserDetailsDto): string {
    return `${person.firstName} ${person.lastName}`;
  }

  /** Clears the fields of the track that is not chosen, so they are not sent. */
  private clearOtherTrack(track: StaffTrack): void {
    if (track === StaffTrack.Teaching) {
      this.form.patchValue({ department: null, designation: '', shiftRoster: null }, { emitEvent: false });
    } else {
      this.form.patchValue({ highestQualification: '', maxWeeklyPeriods: null, substituteEligible: false, eligibleGradeLevels: [], subjectSpecialisations: [] }, { emitEvent: false });
    }
  }

  save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    const teaching = value.track === StaffTrack.Teaching;
    const command = new OnboardStaffCommand({
      userDetailsId: value.person ?? '',
      campusId: value.campus ?? '',
      track: value.track,
      contractType: value.contractType,
      dateOfBirth: value.dateOfBirth ?? undefined,
      joiningDate: value.joiningDate ?? undefined,
      highestQualification: teaching ? value.highestQualification?.trim() : undefined,
      maxWeeklyPeriods: teaching ? (value.maxWeeklyPeriods ?? undefined) : undefined,
      substituteEligible: teaching ? value.substituteEligible : undefined,
      eligibleGradeLevels: teaching ? value.eligibleGradeLevels : undefined,
      subjectSpecialisations: teaching ? value.subjectSpecialisations : undefined,
      department: teaching ? undefined : departmentForApi(value.department),
      designation: teaching ? undefined : value.designation?.trim(),
      shiftRoster: teaching ? undefined : shiftForApi(value.shiftRoster),
    });

    this.busy.set(true);
    this.errors.set([]);
    this.staff.onboardStaff(command).subscribe({
      next: (id) => {
        this.busy.set(false);
        this.toast.success($localize`:@@staff.onboarded:Staff member onboarded.`);
        void this.router.navigate(['/staff', id]);
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
