import { ChangeDetectionStrategy, Component, DestroyRef, ElementRef, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormPageComponent } from '../../shared/components/entity-form/form-page.component';
import { FormSectionComponent } from '../../shared/components/entity-form/form-section.component';
import { HasUnsavedChanges } from '../../shared/components/entity-form/unsaved-changes.guard';
import { BreadcrumbItem } from '../../shared/models/navigation.models';
import { ToastService } from '../../shared/services/toast.service';
import {
  CampusesClient,
  CampusDto,
  OnboardStaffCommand,
  StaffProfilesClient,
  StaffTrack,
  UserDetailsClient,
  UserDetailsDto,
  UserType,
} from '../../web-api-client';
import { StaffEmploymentFieldsComponent } from './staff-employment-fields.component';
import { createEmploymentForm, employmentRequest } from './staff-employment-form';
import { saveOnboardingExtras } from './staff-onboarding-extras';
import { ibanValidator, regionalStaffIdValidator, STAFF_SALARY_MAX, trackLabel } from './staff.logic';

/**
 * Onboards a teacher or other staff member on one track (EDP-52). The fields of the other track are hidden and cleared, so a
 * profile holds one track only. The server checks every rule again (age, the period cap, duplicates, campus access).
 */
@Component({
  selector: 'app-staff-onboarding-page',
  imports: [
    ReactiveFormsModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    FormPageComponent,
    FormSectionComponent,
    StaffEmploymentFieldsComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './staff-onboarding.page.html',
  styleUrl: './staff.css',
})
export class StaffOnboardingPage implements OnInit, HasUnsavedChanges {
  private readonly staff = inject(StaffProfilesClient);
  private readonly users = inject(UserDetailsClient);
  private readonly campuses = inject(CampusesClient);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);

  private readonly fb = inject(FormBuilder);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly tracks = [StaffTrack.Teaching, StaffTrack.NonTeaching];
  protected readonly trackLabel = trackLabel;

  readonly form = this.fb.group({
    person: [null as string | null, Validators.required],
    campus: [null as string | null, Validators.required],
  });
  /** Optional: saved right after the profile exists, through their own endpoints and rules. */
  readonly pay = this.fb.group({
    regionalStaffId: ['', regionalStaffIdValidator()],
    iban: ['', ibanValidator()],
    monthlySalary: [null as number | null, [Validators.min(0.01), Validators.max(STAFF_SALARY_MAX)]],
  });
  protected readonly maxSalary = STAFF_SALARY_MAX;
  readonly employment = createEmploymentForm(this.fb, inject(DestroyRef), new Date());

  /** The three groups together, for the Save bar and the question before leaving. */
  protected readonly all = this.fb.group({ assignment: this.form, employment: this.employment, pay: this.pay });
  protected readonly breadcrumbs: readonly BreadcrumbItem[] = [
    { label: $localize`:@@staff.directoryTitle:Staff`, route: '/staff' },
    { label: $localize`:@@staff.onboardTitle:Onboard staff` },
  ];

  /** People of the school who can be onboarded: teachers, principals and other staff (not students or parents). */
  protected readonly people = signal<readonly UserDetailsDto[]>([]);
  protected readonly campusList = signal<readonly CampusDto[]>([]);
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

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

  hasUnsavedChanges(): boolean {
    return this.all.dirty;
  }

  protected back(): void {
    void this.router.navigate(['/staff']);
  }

  protected personName(person: UserDetailsDto): string {
    return `${person.firstName} ${person.lastName}`;
  }

  save(): void {
    if (this.busy() || !readyToSave(this.all, this.host)) {
      return;
    }

    const value = this.form.getRawValue();
    const command = new OnboardStaffCommand({
      userDetailsId: value.person ?? '',
      campusId: value.campus ?? '',
      ...employmentRequest(this.employment),
    });

    this.busy.set(true);
    this.errors.set([]);
    this.staff.onboardStaff(command).subscribe({
      next: (id) => this.savePay(id),
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
        this.host.scrollIntoView?.({ block: 'start' });
      },
    });
  }

  /** The profile exists by now, so a refused value is reported and the profile still opens, where it can be corrected. */
  private savePay(id: string): void {
    saveOnboardingExtras(this.staff, id, this.pay.getRawValue()).subscribe({
      complete: () => {
        this.toast.success($localize`:@@staff.onboarded:Staff member onboarded.`);
        this.open(id);
      },
      error: (error: unknown) => {
        const reason = problemMessages(error)[0] ?? '';
        this.toast.error($localize`:@@staff.onboardedPartly:Staff member onboarded, but the staff ID, bank account or salary was not saved: ${reason}:reason:`);
        this.open(id);
      },
    });
  }

  private open(id: string): void {
    this.all.markAsPristine();
    void this.router.navigate(['/staff', id]);
  }
}
