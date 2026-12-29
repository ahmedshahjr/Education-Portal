import { ChangeDetectionStrategy, Component, computed, effect, inject, OnInit, signal, untracked, WritableSignal } from '@angular/core';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink, ActivatedRoute } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatTabsModule } from '@angular/material/tabs';
import { Observable } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { DecimalPipe } from '@angular/common';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { RightsService } from '../../core/rights/rights.service';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { departmentOf, exitDepartmentLabel, exitStatusLabel } from '../exit-clearances/exit-clearances.logic';
import { classLevelLabel } from '../school-page/school-page.labels';
import { ToastService } from '../../shared/services/toast.service';
import {
  AccessRight,
  ClearanceStanding,
  ClearanceType,
  DecideSalaryChangeCommand,
  ExitClearanceDto,
  ExitClearancesClient,
  ExitDepartment,
  ModuleCode,
  StaffClearanceDto,
  StaffClearancesClient,
  NonTeachingDepartment,
  RequestSalaryChangeCommand,
  SetStaffAllowanceCommand,
  SetStaffSecureDetailsCommand,
  SalaryChangeDto,
  SalaryChangeStatus,
  ShiftRoster,
  StaffProfileDto,
  ClassLevel,
  StaffProfilesClient,
  StaffTrack,
  TeachingSubject,
} from '../../web-api-client';
import {
  contractLabel,
  departmentLabel,
  ibanValidator,
  clearanceStandingLabel,
  clearanceTypeLabel,
  regionalStaffIdValidator,
  salaryStatusLabel,
  shiftLabel,
  subjectLabel,
  STAFF_SALARY_MAX,
  allowanceValidator,
  trackLabel,
} from './staff.logic';

/**
 * One staff member's profile (HR & Payroll module, EDP-52): the contract, and the fields of their track only. Another school's
 * profile is not found, and a campus the user may not see is refused, both by the server.
 */
@Component({
  selector: 'app-staff-profile-page',
  imports: [RouterLink, 
    CalendarDatePipe,
    DecimalPipe,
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
  private readonly clearancesClient = inject(StaffClearancesClient);
  private readonly exitsClient = inject(ExitClearancesClient);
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
  protected readonly allowanceError = signal<string | null>(null);
  protected readonly allowanceControl = new FormControl<number | null>(null, [Validators.required, allowanceValidator()]);
  protected readonly allowanceMax = STAFF_SALARY_MAX;
  protected readonly canViewCompensation = () => this.rights.can(ModuleCode.HrPayroll, AccessRight.View);

  protected subjectsText(subjects: readonly TeachingSubject[] | null | undefined): string {
    return (subjects ?? []).map((subject) => subjectLabel(subject)).join(', ');
  }

  protected gradeLevelsText(levels: readonly ClassLevel[] | null | undefined): string {
    return (levels ?? []).map((level) => classLevelLabel(level)).join(', ');
  }
  protected readonly teachingTabLabel = $localize`:@@staff.tabTeaching:Teaching profile`;
  protected readonly nonTeachingTabLabel = $localize`:@@staff.tabNonTeaching:Non-teaching profile`;
  protected readonly regionalStaffIdControl = new FormControl<string>('', { nonNullable: true, validators: [regionalStaffIdValidator()] });
  protected readonly ibanControl = new FormControl<string>('', { nonNullable: true, validators: [ibanValidator()] });
  protected readonly secureError = signal<string | null>(null);
  /** Once the profile is in, loads this person's clearances and exits. It runs after the profile response, not inside it. */
  private readonly loadPersonRecords = effect(() => {
    const profile = this.profile();
    if (profile) {
      untracked(() => {
        this.loadClearances(profile);
        this.loadExits(profile);
      });
    }
  });
  protected readonly clearances = signal<StaffClearanceDto[]>([]);
  protected readonly clearanceError = signal<string | null>(null);
  protected readonly exits = signal<ExitClearanceDto[]>([]);
  protected readonly exitError = signal<string | null>(null);
  protected readonly clearanceTypeLabel = clearanceTypeLabel;
  protected readonly clearanceStandingLabel = clearanceStandingLabel;
  protected readonly exitStatusLabel = exitStatusLabel;
  protected readonly exitDepartmentLabel = exitDepartmentLabel;
  protected readonly departmentOf = departmentOf;
  protected readonly departments: readonly ExitDepartment[] = [ExitDepartment.Library, ExitDepartment.Inventory, ExitDepartment.Loans];
  protected readonly clearedText = $localize`:@@exitClearances.clearedBadge:Cleared`;
  protected readonly waitingText = $localize`:@@exitClearances.pendingBadge:Waiting`;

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

  /** This person's clearances on the profile's campus. The server limits the list to the campus; the page keeps this person's rows. */
  protected loadClearances(profile: StaffProfileDto): void {
    this.loadForPerson(
      this.clearancesClient.getClearances(undefined, profile.campusId, undefined, undefined),
      profile.personId,
      this.clearances,
      this.clearanceError,
    );
  }

  /** This person's exits on the profile's campus, with each department's sign-off. Actions stay on the exit screen. */
  protected loadExits(profile: StaffProfileDto): void {
    this.loadForPerson(this.exitsClient.getExits(profile.campusId, undefined), profile.personId, this.exits, this.exitError);
  }

  /** Subscribes to a campus list and keeps the rows of one person; a failure shows its problem message. */
  private loadForPerson<T extends { staffId: string }>(
    request: Observable<T[]>,
    personId: string,
    rows: WritableSignal<T[]>,
    failure: WritableSignal<string | null>,
  ): void {
    request.subscribe({
      next: (list) => rows.set(list.filter((row) => row.staffId === personId)),
      error: (err: unknown) => failure.set(problemMessages(err)[0] ?? ''),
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

  /** Sets the monthly allowance (zero removes it). The server checks the limits again and audits the change. */
  protected saveAllowance(): void {
    const amount = this.allowanceControl.value;
    if (this.allowanceControl.invalid || amount === null) {
      this.allowanceControl.markAsTouched();
      return;
    }
    const id = this.route.snapshot.paramMap.get('id') ?? '';
    this.client.setAllowance(id, new SetStaffAllowanceCommand({ id, amount })).subscribe({
      next: () => {
        this.allowanceControl.reset(null);
        this.allowanceError.set(null);
        this.toast.success($localize`:@@staff.allowanceSaved:Monthly allowance saved.`);
        this.loadProfile();
      },
      error: (err: unknown) => this.allowanceError.set(problemMessages(err)[0] ?? ''),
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
