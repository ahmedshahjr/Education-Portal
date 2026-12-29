import { achievementCategoryLabel } from '../clubs/clubs.logic';
import { afterNextRender, ChangeDetectionStrategy, Component, DestroyRef, computed, effect, ElementRef, inject, Injector, signal, TemplateRef, untracked, viewChild } from '@angular/core';
import { DOCUMENT } from '@angular/common';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { debounceTime } from 'rxjs';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatTabsModule } from '@angular/material/tabs';
import { ToastService } from '../../shared/services/toast.service';
import { problemMessages } from '../../core/http/problem-details';
import { CampusScopeService } from '../../core/campus/campus-scope.service';
import { ActivatedRoute } from '@angular/router';
import { BadgeTone, StatusBadgeComponent } from '../../shared/components/status-badge/status-badge.component';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { StudentProfileEditComponent } from './student-profile-edit/student-profile-edit.component';
import { StudentLeavingClearanceComponent } from './student-leaving-clearance/student-leaving-clearance.component';
import { StudentTransferCertificatesComponent } from './student-transfer-certificates/student-transfer-certificates.component';
import { StudentTransferComponent } from './student-transfer/student-transfer.component';
import { dateKey, fromApiDate } from '../academic-calendar/academic-calendar.logic';
import { saveDownload } from '../../shared/files/save-file';
import {
  AccessRight,
  ChangeStudentStatusCommand,
  ClassLevel,
  EnrolmentStatus,
  Gender,
  StudentDirectoryItemDto,
  StudentDocumentDto,
  StudentEnrolmentDto,
  StudentGuardianDto,
  StudentLeavingBlockersDto,
  StudentLeavingClient,
  StudentProfileDto,
  StudentsClient,
  SectionListItemDto,
  SectionsClient,
  StudentStatus,
} from '../../web-api-client';
import { CLASS_LEVELS, classLevelLabel } from '../school-page/school-page.labels';
import { RightsService } from '../../core/rights/rights.service';
import { MODULE_CODES } from '../../core/modules/modules.service';
import { AuthService } from '../../core/auth/auth.service';
import { StudentLoginComponent } from './student-login/student-login.component';

/** The longest reason of a status change the server accepts (StudentStatusChange.ReasonMaxLength), repeated here for the form. */
export const STATUS_REASON_MAX_LENGTH = 500;

/** A row of the student directory table. */
interface StudentRow {
  readonly id: string;
  readonly admissionNumber: string;
  readonly name: string;
  readonly campusName: string;
  readonly classApplied: string;
  readonly rollNumber: string;
  readonly admissionDate: string;
  readonly guardianPhone: string;
  readonly status: StudentStatus;
  readonly gradeSection: string;
  readonly guardianName: string;
}

/** The profile tabs, in the order of the template. */
export const PROFILE_TABS = { overview: 0, guardians: 1, enrolments: 2, documents: 3, status: 4, achievements: 5 } as const;

/** What a row action opens. */
type RowAction = 'view' | 'transfer' | 'withdraw';

/** Joins a student's name parts, leaving out a missing middle name. */
export const fullName = (first: string, middle: string | null | undefined, last: string): string =>
  [first, middle, last].filter((part) => !!part && part.trim() !== '').join(' ');

/**
 * The student directory of the selected campus (Students module, EDP-30). Staff find a student by name or class and open
 * the student's overview with its enrolments. Read only: the server decides which campuses and records the user may see.
 */
@Component({
  selector: 'app-student-directory-page',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatDatepickerModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatTabsModule,
    DataTableComponent,
    StatusBadgeComponent,
    PageHeaderComponent,
    CalendarDatePipe,
    StudentLeavingClearanceComponent,
    StudentTransferCertificatesComponent,
    StudentTransferComponent,
    StudentLoginComponent,
    StudentProfileEditComponent,
  ],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './student-directory.page.html',
  styleUrl: './student-directory.css',
})
export class StudentDirectoryPage {
  private readonly client = inject(StudentsClient);
  private readonly toast = inject(ToastService);
  private readonly leaving = inject(StudentLeavingClient);
  private readonly document = inject(DOCUMENT);
  protected readonly campusScope = inject(CampusScopeService);
  /** Only an administrator may give a student a login (the server refuses anyone else). */
  protected readonly isAdministrator = inject(AuthService).isAdministrator;

  /** The directory filters. The server applies them, so the list and the export match. An empty value means any. */
  protected readonly filters = inject(FormBuilder).nonNullable.group({
    search: [''],
    status: [''],
    gender: [''],
    academicYear: [''],
    grade: [''],
    section: [''],
  });
  protected readonly gradeOptions: readonly ClassLevel[] = CLASS_LEVELS;
  protected readonly gradeLabel = classLevelLabel;
  /** The sections of the school, for the section filter (EDP-30). */
  protected readonly sections = signal<readonly SectionListItemDto[]>([]);
  private readonly sectionsClient = inject(SectionsClient);
  protected readonly statusOptions: readonly StudentStatus[] = [
    StudentStatus.Active,
    StudentStatus.Suspended,
    StudentStatus.Withdrawn,
    StudentStatus.TransferredOut,
    StudentStatus.Graduated,
  ];
  protected readonly genderOptions: readonly Gender[] = [Gender.Female, Gender.Male, Gender.Other];

  protected readonly reasonMax = STATUS_REASON_MAX_LENGTH;
  protected readonly statusForm = inject(FormBuilder).nonNullable.group({
    status: [StudentStatus.Suspended as StudentStatus, Validators.required],
    reason: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(STATUS_REASON_MAX_LENGTH)]],
    effectiveDate: [null as Date | null, Validators.required],
  });
  protected readonly statusErrors = signal<readonly string[]>([]);
  /** The status the form has chosen, read as a signal so the clearance check follows the choice. */
  private readonly chosenStatus = toSignal(this.statusForm.controls.status.valueChanges, { initialValue: this.statusForm.controls.status.value });
  /** What blocks the student from leaving, read before a withdrawal (EDP-30). Null while it loads. */
  protected readonly clearance = signal<StudentLeavingBlockersDto | null>(null);
  protected readonly clearanceError = signal<string | null>(null);
  /** True when the chosen change is a withdrawal or transfer out and the student still has something to clear. */
  protected readonly blockedFromLeaving = computed(() => {
    const status = this.chosenStatus();
    const leaving = status === StudentStatus.Withdrawn || status === StudentStatus.TransferredOut;
    const blockers = this.clearance();
    return leaving && !!blockers && !blockers.canLeave;
  });
  protected readonly statusBusy = signal(false);

  /** The moves the server allows from the student's current status (Student.CanMoveTo), so the form offers only those. */
  protected readonly allowedTargets = computed<readonly StudentStatus[]>(() => {
    switch (this.profile()?.status) {
      case StudentStatus.Active:
        return [StudentStatus.Suspended, StudentStatus.Withdrawn, StudentStatus.TransferredOut];
      case StudentStatus.Suspended:
        return [StudentStatus.Active, StudentStatus.Withdrawn, StudentStatus.TransferredOut];
      default:
        return [];
    }
  });

  /** True once a student has left the school: the record is kept, and no further change is allowed. */
  protected readonly hasLeft = computed(() => {
    const status = this.profile()?.status;
    return status !== undefined && this.left(status);
  });

  protected readonly students = signal<readonly StudentDirectoryItemDto[]>([]);
  protected readonly loadError = signal<string | null>(null);
  private readonly injector = inject(Injector);
  private readonly profilePanel = viewChild<unknown, ElementRef<HTMLElement>>('profilePanel', { read: ElementRef });
  protected readonly profile = signal<StudentProfileDto | null>(null);
  protected readonly achievementLabel = achievementCategoryLabel;
  protected readonly profileError = signal<string | null>(null);

  protected readonly rows = computed<readonly StudentRow[]>(() =>
    this.students().map((s) => ({
      id: s.id,
      admissionNumber: s.admissionNumber ?? '',
      name: fullName(s.firstName, s.middleName, s.lastName),
      campusName: s.campusName ?? '',
      classApplied: s.classApplied,
      rollNumber: s.rollNumber ?? '',
      admissionDate: dateKey(fromApiDate(s.admissionDate)),
      guardianPhone: s.guardianPhone,
      status: s.status,
      gradeSection: [s.level ? classLevelLabel(s.level as unknown as ClassLevel) : '', s.sectionName ?? ''].filter((part) => part !== '').join(' · '),
      guardianName: s.primaryGuardianName ?? '',
    })),
  );

  /** A date-only value from the API, as a local date for the calendarDate pipe. */
  protected day(value: Date): Date {
    return fromApiDate(value);
  }

  protected readonly fullProfileName = computed(() => {
    const p = this.profile();
    return p ? fullName(p.firstName, p.middleName, p.lastName) : '';
  });

  private readonly statusCell = viewChild<TemplateRef<DataTableCellContext<StudentRow>>>('statusCell');
  private readonly actionsCell = viewChild<TemplateRef<DataTableCellContext<StudentRow>>>('actionsCell');
  /** The open profile tab. */
  protected readonly tab = signal<number>(PROFILE_TABS.overview);

  protected readonly columns = computed<DataTableColumn<StudentRow>[]>(() => [
    { key: 'admissionNumber', header: $localize`:@@students.colAdmissionNumber:Admission #`, valueFn: (r) => r.admissionNumber },
    { key: 'name', header: $localize`:@@students.colName:Name`, valueFn: (r) => r.name },
    { key: 'campusName', header: $localize`:@@students.colCampus:Campus`, valueFn: (r) => r.campusName },
    { key: 'gradeSection', header: $localize`:@@students.colGradeSection:Grade / Section`, valueFn: (r) => r.gradeSection },
    { key: 'rollNumber', header: $localize`:@@students.colRoll:Roll #`, valueFn: (r) => r.rollNumber },
    { key: 'admissionDate', header: $localize`:@@students.colAdmitted:Admitted`, sortable: false, valueFn: (r) => r.admissionDate },
    { key: 'guardianName', header: $localize`:@@students.colPrimaryGuardian:Primary guardian`, valueFn: (r) => r.guardianName },
    { key: 'guardianPhone', header: $localize`:@@students.colGuardianPhone:Guardian phone`, valueFn: (r) => r.guardianPhone },
    { key: 'status', header: $localize`:@@students.colStatus:Status`, valueFn: (r) => this.statusLabel(r.status), cell: this.statusCell() },
    { key: 'actions', header: $localize`:@@students.colActions:Actions`, sortable: false, valueFn: () => '', cell: this.actionsCell() },
  ]);

  protected readonly enrolmentColumns: DataTableColumn<StudentEnrolmentDto>[] = [
    { key: 'academicYear', header: $localize`:@@students.colYear:Academic year`, valueFn: (e) => e.academicYear },
    { key: 'level', header: $localize`:@@students.colLevel:Level`, valueFn: (e) => e.level },
  ];

  /** The student's enrolments in school-year order, oldest first, for the history timeline. */
  protected readonly timeline = computed(() =>
    [...(this.profile()?.enrolments ?? [])].sort((a, b) => a.academicYear.localeCompare(b.academicYear)),
  );

  /** The admission checklist of the student's admission (EDP-29): each document, whether it is required, and whether it was received. */
  protected readonly documentColumns: DataTableColumn<StudentDocumentDto>[] = [
    { key: 'name', header: $localize`:@@students.colDocument:Document`, valueFn: (d) => d.name },
    {
      key: 'requirement',
      header: $localize`:@@students.colRequirement:Requirement`,
      valueFn: (d) => (d.isCritical ? $localize`:@@students.requirementCritical:Required` : $localize`:@@students.requirementOptional:Optional`),
    },
    {
      key: 'status',
      header: $localize`:@@students.colDocumentStatus:Status`,
      valueFn: (d) => (d.receivedAt ? $localize`:@@students.documentReceived:Received` : $localize`:@@students.documentMissing:Missing`),
    },
  ];

  protected readonly guardianColumns: DataTableColumn<StudentGuardianDto>[] = [
    { key: 'name', header: $localize`:@@students.colGuardian:Guardian`, valueFn: (g) => g.name },
    { key: 'phone', header: $localize`:@@students.colPhone:Phone`, valueFn: (g) => g.phone },
    { key: 'custody', header: $localize`:@@students.colCustody:Legal custody`, valueFn: (g) => this.yesNo(g.hasLegalCustody) },
    { key: 'collect', header: $localize`:@@students.colCollect:Can collect`, valueFn: (g) => this.yesNo(g.canCollectStudent) },
    { key: 'academic', header: $localize`:@@students.colAcademicNotices:Academic notices`, valueFn: (g) => this.yesNo(g.receivesAcademicNotices) },
    { key: 'financial', header: $localize`:@@students.colFinancialNotices:Financial notices`, valueFn: (g) => this.yesNo(g.receivesFinancialNotices) },
  ];

  constructor() {
    // A dashboard drill-down names the campus to show; the server still checks it on every request.
    const requested = inject(ActivatedRoute).snapshot.queryParamMap.get('campusId');
    if (requested) {
      this.campusScope.select(requested);
    }
    this.sectionsClient.getSections().subscribe({
      next: (list) => this.sections.set(list),
      error: () => this.sections.set([]),
    });
    // Reload whenever the staff member picks another campus; the server still checks the campus on every request.
    effect(() => {
      const campusId = this.campusScope.selectedId();
      untracked(() => this.load(campusId));
    });
    // Reload when a filter changes. Typing waits a moment so the search runs once per pause.
    this.filters.valueChanges
      .pipe(debounceTime(300), takeUntilDestroyed(inject(DestroyRef)))
      .subscribe(() => this.load(this.campusScope.selectedId()));
  }

  protected load(campusId: string): void {
    this.loadError.set(null);
    this.profile.set(null);
    const f = this.filters.getRawValue();
    this.client
      .getDirectory(
        f.search.trim() || undefined,
        campusId || undefined,
        (f.status as StudentStatus) || undefined,
        (f.gender as Gender) || undefined,
        f.academicYear.trim() || undefined,
        (f.grade as ClassLevel) || undefined,
        f.section || undefined,
      )
      .subscribe({
      next: (list) => this.students.set(list),
      error: (err) => this.loadError.set(problemMessages(err)[0] ?? ''),
    });
  }

  /** Reloads the open student's profile, after a transfer changed its enrolments. */
  protected reloadProfile(): void {
    const id = this.profile()?.id;
    if (id) {
      this.client.getProfile(id).subscribe({
        next: (p) => this.profile.set(p),
        error: (err) => this.profileError.set(problemMessages(err)[0] ?? ''),
      });
    }
  }

  protected statusTone(status: StudentStatus): BadgeTone {
    switch (status) {
      case StudentStatus.Active:
        return 'success';
      case StudentStatus.Suspended:
        return 'warning';
      case StudentStatus.Graduated:
        return 'primary';
      default:
        return 'error';
    }
  }

  /** Transfer shows for a student still at the school, to a user with the Academic setup Edit right. */
  protected canMove(row: StudentRow): boolean {
    return !this.left(row.status) && this.rights.can(MODULE_CODES.academicSetup, AccessRight.Edit);
  }

  /** Withdraw shows for a student still at the school, to a user with the Students Edit right. */
  protected canWithdraw(row: StudentRow): boolean {
    return !this.left(row.status) && this.rights.can(MODULE_CODES.students, AccessRight.Edit);
  }

  /** Opens the student on the tab the action works in. The button click must not count as a row click too. */
  protected act(event: Event, row: StudentRow, action: RowAction): void {
    event.stopPropagation();
    this.open(row);
    if (action === 'transfer') {
      this.tab.set(PROFILE_TABS.enrolments);
    } else if (action === 'withdraw') {
      this.tab.set(PROFILE_TABS.status);
      this.statusForm.controls.status.setValue(StudentStatus.Withdrawn);
    }
  }

  private left(status: StudentStatus): boolean {
    return status === StudentStatus.Withdrawn || status === StudentStatus.TransferredOut || status === StudentStatus.Graduated;
  }

  protected open(row: StudentRow): void {
    this.tab.set(PROFILE_TABS.overview);
    this.profileError.set(null);
    this.statusErrors.set([]);
    this.statusForm.reset({ status: StudentStatus.Suspended, reason: '', effectiveDate: null });
    this.clearance.set(null);
    this.clearanceError.set(null);
    this.client.getProfile(row.id).subscribe({
      next: (p) => {
        this.profile.set(p);
        this.showProfile();
      },
      error: (err) => this.profileError.set(problemMessages(err)[0] ?? ''),
    });
    this.leaving.getLeavingClearance(row.id).subscribe({
      next: (blockers) => this.clearance.set(blockers),
      error: (err) => this.clearanceError.set(problemMessages(err)[0] ?? ''),
    });
  }

  /** Brings the opened student into view: the panel is below the table, out of sight on most screens (EDP-38). */
  private showProfile(): void {
    afterNextRender(() => this.profilePanel()?.nativeElement.scrollIntoView?.({ block: 'start' }), { injector: this.injector });
  }

  private readonly rights = inject(RightsService);
  /** The export button needs the Students Export right on the selected campus; the server checks it again. */
  protected readonly canExport = computed(() => this.rights.can(MODULE_CODES.students, AccessRight.Export, this.campusScope.selectedId() || undefined));

  /** Downloads the directory of the selected campus as CSV, with the filters applied. The server checks the Export right. */
  protected exportCsv(): void {
    const campusId = this.campusScope.selectedId();
    if (!campusId) {
      return;
    }
    const f = this.filters.getRawValue();
    saveDownload(
      this.document,
      this.client.exportDirectory(
        f.search.trim() || undefined,
        campusId,
        (f.status as StudentStatus) || undefined,
        (f.gender as Gender) || undefined,
        f.academicYear.trim() || undefined,
        (f.grade as ClassLevel) || undefined,
        f.section || undefined,
      ),
      'students.csv',
      (err) => this.toast.error(err),
    );
  }

  /** The gender name shown in a select, translated. */
  protected genderLabel(gender: Gender): string {
    switch (gender) {
      case Gender.Female:
        return $localize`:@@students.genderFemale:Female`;
      case Gender.Male:
        return $localize`:@@students.genderMale:Male`;
      case Gender.Other:
        return $localize`:@@students.genderOther:Other`;
    }
  }

  /** The status name shown in a select, translated (the enum names are sent by the API). */
  protected yesNo(value: boolean): string {
    return value ? $localize`:@@students.flagYes:Yes` : $localize`:@@students.flagNo:No`;
  }

  /** The enrolment's place in its school year, shown in the enrolment history (EDP-38 statuses). */
  protected enrolmentStatusLabel(status: EnrolmentStatus): string {
    switch (status) {
      case EnrolmentStatus.Active:
        return $localize`:@@students.enrolmentActive:In class`;
      case EnrolmentStatus.Completed:
        return $localize`:@@students.enrolmentCompleted:Moved on`;
      case EnrolmentStatus.Graduated:
        return $localize`:@@students.enrolmentGraduated:Graduated`;
      case EnrolmentStatus.Transferred:
        return $localize`:@@students.enrolmentTransferred:Transferred`;
    }
  }

  protected statusLabel(status: StudentStatus): string {
    switch (status) {
      case StudentStatus.Active:
        return $localize`:@@students.statusActive:Active`;
      case StudentStatus.Suspended:
        return $localize`:@@students.statusSuspended:Suspended`;
      case StudentStatus.Withdrawn:
        return $localize`:@@students.statusWithdrawn:Withdrawn`;
      case StudentStatus.TransferredOut:
        return $localize`:@@students.statusTransferredOut:Transferred out`;
      case StudentStatus.Graduated:
        return $localize`:@@students.statusGraduated:Graduated`;
    }
  }

  /** Sends the status change. The form repeats the server rules first: a reason, and an effective date not before admission. */
  protected changeStatus(): void {
    const p = this.profile();
    if (!p || this.statusForm.invalid) {
      this.statusForm.markAllAsTouched();
      return;
    }

    const value = this.statusForm.getRawValue();
    const effective = value.effectiveDate;
    if (effective && effective < fromApiDate(p.admissionDate)) {
      this.statusErrors.set([$localize`:@@students.dateBeforeAdmission:The change cannot take effect before the admission date.`]);
      return;
    }

    if (this.blockedFromLeaving()) {
      this.statusErrors.set([$localize`:@@students.leavingBlocked:This student cannot leave yet. Clear the library books, school assets and fees first.`]);
      return;
    }

    this.statusBusy.set(true);
    this.statusErrors.set([]);
    this.client
      .changeStatus(
        p.id,
        new ChangeStudentStatusCommand({ studentId: p.id, status: value.status, reason: value.reason.trim(), effectiveDate: effective ?? undefined }),
      )
      .subscribe({
        next: (result) => {
          this.statusBusy.set(false);
          this.toast.success(
            result.transferCertificateNumber
              ? $localize`:@@students.leftWithCertificate:Student left. Transfer Certificate ${result.transferCertificateNumber}:certificate: issued.`
              : $localize`:@@students.statusSaved:Status changed.`,
          );
          this.open({ id: p.id } as StudentRow);
          this.load(this.campusScope.selectedId());
        },
        error: (err) => {
          this.statusBusy.set(false);
          this.statusErrors.set(problemMessages(err));
        },
      });
  }
}
