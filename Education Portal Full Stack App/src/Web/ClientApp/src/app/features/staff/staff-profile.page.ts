import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatTabsModule } from '@angular/material/tabs';
import { problemMessages } from '../../core/http/problem-details';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { RightsService } from '../../core/rights/rights.service';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { ToastService } from '../../shared/services/toast.service';
import {
  AccessRight,
  DecideSalaryChangeCommand,
  ModuleCode,
  NonTeachingDepartment,
  RequestSalaryChangeCommand,
  SetStaffSecureDetailsCommand,
  SalaryChangeDto,
  SalaryChangeStatus,
  ShiftRoster,
  StaffProfileDto,
  StaffProfilesClient,
  StaffTrack,
} from '../../web-api-client';
import {
  contractLabel,
  departmentLabel,
  ibanValidator,
  regionalStaffIdValidator,
  salaryStatusLabel,
  shiftLabel,
  STAFF_SALARY_MAX,
  trackLabel,
} from './staff.logic';

/**
 * One staff member's profile (HR & Payroll module, EDP-52): the contract, and the fields of their track only. Another school's
 * profile is not found, and a campus the user may not see is refused, both by the server.
 */
@Component({
  selector: 'app-staff-profile-page',
  imports: [
    CalendarDatePipe,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatTabsModule,
    PageHeaderComponent,
    ReactiveFormsModule,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './staff-profile.page.html',
  styleUrl: './staff.css',
})
export class StaffProfilePage implements OnInit {
  private readonly client = inject(StaffProfilesClient);
  private readonly route = inject(ActivatedRoute);
  private readonly toast = inject(ToastService);
  protected readonly rights = inject(RightsService);

  protected readonly profile = signal<StaffProfileDto | null>(null);
  protected readonly heading = computed(() => {
    const p = this.profile();
    return p ? `${p.firstName} ${p.lastName}` : '';
  });
  protected readonly code = computed(() => this.profile()?.employeeCode ?? '');
  protected readonly loadError = signal<string | null>(null);
  protected readonly teaching = StaffTrack.Teaching;
  protected readonly trackLabel = trackLabel;
  protected readonly contractLabel = contractLabel;
  protected readonly salaryChanges = signal<SalaryChangeDto[]>([]);
  protected readonly salaryError = signal<string | null>(null);
  protected readonly salaryPending = SalaryChangeStatus.Pending;
  protected readonly maxSalary = STAFF_SALARY_MAX;
  protected readonly salaryStatusLabel = salaryStatusLabel;
  protected readonly salaryForm = new FormControl<number | null>(null, [
    Validators.required,
    Validators.min(0.01),
    Validators.max(STAFF_SALARY_MAX),
  ]);
  protected readonly canRequestSalary = () => this.rights.can(ModuleCode.HrPayroll, AccessRight.Edit);
  protected readonly canDecideSalary = () => this.rights.can(ModuleCode.HrPayroll, AccessRight.Approve);
  protected readonly canEditSecure = () => this.rights.can(ModuleCode.HrPayroll, AccessRight.Edit);
  protected readonly canViewCompensation = () => this.rights.can(ModuleCode.HrPayroll, AccessRight.View);
  protected readonly teachingTabLabel = $localize`:@@staff.tabTeaching:Teaching profile`;
  protected readonly nonTeachingTabLabel = $localize`:@@staff.tabNonTeaching:Non-teaching profile`;
  protected readonly regionalStaffIdControl = new FormControl<string>('', { nonNullable: true, validators: [regionalStaffIdValidator()] });
  protected readonly ibanControl = new FormControl<string>('', { nonNullable: true, validators: [ibanValidator()] });
  protected readonly secureError = signal<string | null>(null);

  ngOnInit(): void {
    this.loadProfile();
    this.loadSalaryChanges();
  }

  protected loadProfile(): void {
    const id = this.route.snapshot.paramMap.get('id') ?? '';
    this.client.getStaffProfile(id).subscribe({
      next: (profile) => this.profile.set(profile),
      error: (err: unknown) => this.loadError.set(problemMessages(err)[0] ?? ''),
    });
  }

  /** Saves the regional staff id and/or the IBAN. An empty field leaves the saved value unchanged; the server encrypts both. */
  protected saveSecureDetails(): void {
    const regionalStaffId = this.regionalStaffIdControl.value.trim();
    const iban = this.ibanControl.value.trim();
    if (this.regionalStaffIdControl.invalid || this.ibanControl.invalid) {
      this.regionalStaffIdControl.markAsTouched();
      this.ibanControl.markAsTouched();
      return;
    }
    if (regionalStaffId === '' && iban === '') {
      return;
    }
    const id = this.route.snapshot.paramMap.get('id') ?? '';
    this.client
      .setSecureDetails(
        id,
        new SetStaffSecureDetailsCommand({
          id,
          regionalStaffId: regionalStaffId === '' ? undefined : regionalStaffId,
          iban: iban === '' ? undefined : iban,
        }),
      )
      .subscribe({
        next: () => {
          this.regionalStaffIdControl.reset('');
          this.ibanControl.reset('');
          this.secureError.set(null);
          this.toast.success($localize`:@@staff.secureSaved:Staff ID and bank account saved.`);
          this.loadProfile();
        },
        error: (err: unknown) => this.secureError.set(problemMessages(err)[0] ?? ''),
      });
  }

  protected loadSalaryChanges(): void {
    const id = this.route.snapshot.paramMap.get('id') ?? '';
    this.client.getSalaryChanges(id).subscribe({
      next: (changes) => this.salaryChanges.set(changes),
      error: (err: unknown) => this.salaryError.set(problemMessages(err)[0] ?? ''),
    });
  }

  /** Asks for a new monthly salary; the server checks the limits and that no other change is pending. */
  protected requestSalary(): void {
    const amount = this.salaryForm.value;
    if (this.salaryForm.invalid || amount === null) {
      this.salaryForm.markAsTouched();
      return;
    }
    const id = this.route.snapshot.paramMap.get('id') ?? '';
    this.client.requestSalaryChange(id, new RequestSalaryChangeCommand({ staffId: id, amount })).subscribe({
      next: () => {
        this.salaryForm.reset();
        this.salaryError.set(null);
        this.toast.success($localize`:@@staff.salaryRequested:Salary change requested.`);
        this.loadSalaryChanges();
      },
      error: (err: unknown) => this.salaryError.set(problemMessages(err)[0] ?? ''),
    });
  }

  /** Approves or rejects a pending change; the server refuses the requester's own change. */
  protected decideSalary(change: SalaryChangeDto, approve: boolean): void {
    if (!change.id) {
      return;
    }
    this.client.decideSalaryChange(change.id, new DecideSalaryChangeCommand({ changeId: change.id, approve })).subscribe({
      next: () => {
        this.salaryError.set(null);
        this.loadSalaryChanges();
      },
      error: (err: unknown) => this.salaryError.set(problemMessages(err)[0] ?? ''),
    });
  }

  /** The generated DTO types the enum fields as client classes; the values are the enum names. */
  protected department(value: unknown): string {
    return value ? departmentLabel(value as NonTeachingDepartment) : '';
  }

  protected shift(value: unknown): string {
    return value ? shiftLabel(value as ShiftRoster) : '';
  }
}
