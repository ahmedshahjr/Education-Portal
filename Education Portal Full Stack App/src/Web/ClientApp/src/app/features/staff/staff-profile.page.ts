import { ChangeDetectionStrategy, Component, computed, effect, inject, OnInit, signal, untracked, WritableSignal } from '@angular/core';
import { RouterLink, ActivatedRoute } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { MatTableModule } from '@angular/material/table';
import { MatTabsModule } from '@angular/material/tabs';
import { Observable } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { DecimalPipe } from '@angular/common';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { RightsService } from '../../core/rights/rights.service';
import { ConfirmationService } from '../../shared/components/confirm-dialog/confirmation.service';
import { FORM_DIALOG } from '../../shared/components/entity-form/form-dialog.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { departmentOf, exitDepartmentLabel, exitStatusLabel } from '../exit-clearances/exit-clearances.logic';
import { classLevelLabel } from '../school-page/school-page.labels';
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
  clearanceStandingLabel,
  clearanceTypeLabel,
  salaryStatusLabel,
  shiftLabel,
  subjectLabel,
  trackLabel,
} from './staff.logic';
import { StaffAmountData, StaffAmountDialog } from './staff-amount.dialog';
import { StaffBankAccountComponent } from './staff-bank-account.component';
import { StaffPhotoComponent } from './staff-photo.component';

/**
 * One staff member's profile (HR & Payroll module, EDP-52): the contract, and the fields of their track only. Another school's
 * profile is not found, and a campus the user may not see is refused, both by the server.
 */
@Component({
  selector: 'app-staff-profile-page',
  imports: [MatTableModule, RouterLink, 
    CalendarDatePipe,
    DecimalPipe,
    MatButtonModule,
    MatCardModule,
    MatTabsModule,
    PageHeaderComponent,
    StaffBankAccountComponent,
    StaffPhotoComponent,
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
  private readonly dialog = inject(MatDialog);
  private readonly confirmation = inject(ConfirmationService);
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
  protected readonly salaryStatusLabel = salaryStatusLabel;
  protected readonly canDecideSalary = () => this.rights.can(ModuleCode.HrPayroll, AccessRight.Approve);
  protected readonly canEditSecure = () => this.rights.can(ModuleCode.HrPayroll, AccessRight.Edit);
  protected readonly canViewCompensation = () => this.rights.can(ModuleCode.HrPayroll, AccessRight.View);

  protected subjectsText(subjects: readonly TeachingSubject[] | null | undefined): string {
    return (subjects ?? []).map((subject) => subjectLabel(subject)).join(', ');
  }

  protected gradeLevel(level: ClassLevel | undefined): string {
    return level ? classLevelLabel(level) : '';
  }

  protected gradeLevelsText(levels: readonly ClassLevel[] | null | undefined): string {
    return (levels ?? []).map((level) => classLevelLabel(level)).join(', ');
  }
  protected readonly teachingTabLabel = $localize`:@@staff.tabTeaching:Teaching profile`;
  protected readonly nonTeachingTabLabel = $localize`:@@staff.tabNonTeaching:Non-teaching profile`;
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

  /** Opens the form that asks for a new salary or sets the allowance, then reads what it changed. */
  protected openAmount(kind: StaffAmountData['kind'], profile: StaffProfileDto): void {
    const data: StaffAmountData = { kind, staffId: profile.id, staffName: this.heading(), amount: kind === 'allowance' ? (profile.monthlyAllowance ?? null) : null };
    this.dialog
      .open(StaffAmountDialog, { ...FORM_DIALOG, data })
      .afterClosed()
      .subscribe((saved: boolean | undefined) => {
        if (saved) {
          if (kind === 'salary') {
            this.loadSalaryChanges();
          } else {
            this.loadProfile();
          }
        }
      });
  }

  protected loadSalaryChanges(): void {
    const id = this.route.snapshot.paramMap.get('id') ?? '';
    this.client.getSalaryChanges(id).subscribe({
      next: (changes) => this.salaryChanges.set(changes),
      error: (err: unknown) => this.salaryError.set(problemMessages(err)[0] ?? ''),
    });
  }

  /** Asks first: a decision can't be taken back. */
  protected confirmSalaryDecision(change: SalaryChangeDto, approve: boolean): void {
    this.confirmation
      .ask({
        kind: approve ? 'question' : 'warning',
        title: approve ? $localize`:@@staff.salaryApproveTitle:Approve this salary change?` : $localize`:@@staff.salaryRejectTitle:Reject this salary change?`,
        item: String(change.amount),
        message: approve
          ? $localize`:@@staff.salaryApproveMessage:It becomes the monthly salary of this staff member.`
          : $localize`:@@staff.salaryRejectMessage:The present salary stays. A new change has to be requested to replace it.`,
        confirmLabel: approve ? $localize`:@@staff.salaryApprove:Approve` : $localize`:@@staff.salaryReject:Reject`,
      })
      .subscribe((confirmed) => {
        if (confirmed) {
          this.decideSalary(change, approve);
        }
      });
  }

  /** Approves or rejects a pending change; the server refuses the requester's own change. */
  private decideSalary(change: SalaryChangeDto, approve: boolean): void {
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
