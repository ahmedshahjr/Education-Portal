import { ChangeDetectionStrategy, Component, computed, effect, inject, input, signal, untracked } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatTabsModule } from '@angular/material/tabs';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { problemMessages } from '../../core/http/problem-details';
import { MODULE_CODES } from '../../core/modules/modules.service';
import { RightsService } from '../../core/rights/rights.service';
import { DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { AccessRight, EnrolmentStatus, StudentDocumentDto, StudentEnrolmentDto, StudentGuardianDto, StudentProfileDto, StudentStatus, StudentsClient } from '../../web-api-client';
import { fromApiDate } from '../academic-calendar/academic-calendar.logic';
import { achievementCategoryLabel } from '../clubs/clubs.logic';
import { StudentLoginComponent } from '../student-directory/student-login/student-login.component';
import { StudentTransferCertificatesComponent } from '../student-directory/student-transfer-certificates/student-transfer-certificates.component';
import { StudentTransferComponent } from '../student-directory/student-transfer/student-transfer.component';
import { fullName, studentStatusLabel } from './student-labels';
import { StudentStatusChangeComponent } from './student-status-change.component';

/** The profile tabs, in the order of the template. */
export const PROFILE_TABS = { overview: 0, guardians: 1, enrolments: 2, documents: 3, status: 4, achievements: 5 } as const;

/** What the directory asked for when it opened the student; it picks the tab. */
export type ProfileAction = 'transfer' | 'withdraw';

/**
 * One student's profile on its own page (EDP-30, EDP-124), so it can be bookmarked and survives a reload. The server
 * decides whether the signed-in user may see the student: another school's or campus's student is refused.
 */
@Component({
  selector: 'app-student-profile-page',
  imports: [
    RouterLink,
    MatButtonModule,
    MatCardModule,
    MatTabsModule,
    DataTableComponent,
    PageHeaderComponent,
    CalendarDatePipe,
    StudentStatusChangeComponent,
    StudentTransferCertificatesComponent,
    StudentTransferComponent,
    StudentLoginComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './student-profile.page.html',
  styleUrl: './student-profile.css',
})
export class StudentProfilePage {
  private readonly client = inject(StudentsClient);
  /** Only an administrator may give a student a login (the server refuses anyone else). */
  protected readonly isAdministrator = inject(AuthService).isAdministrator;
  private readonly rights = inject(RightsService);
  protected readonly canEdit = computed(() => this.rights.can(MODULE_CODES.students, AccessRight.Edit));

  /** The student's public id, from the route. */
  readonly id = input.required<string>();
  /** The action named in the URL (`?action=`). */
  readonly action = input<ProfileAction | undefined>(undefined);

  protected readonly profile = signal<StudentProfileDto | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly tab = signal<number>(PROFILE_TABS.overview);
  protected readonly requestedStatus = computed(() => (this.action() === 'withdraw' ? StudentStatus.Withdrawn : null));
  protected readonly name = computed(() => {
    const p = this.profile();
    return p ? fullName(p.firstName, p.middleName, p.lastName) : $localize`:@@students.profileTitle:Student`;
  });
  protected readonly statusLabel = studentStatusLabel;
  protected readonly achievementLabel = achievementCategoryLabel;

  /** The student's enrolments in school-year order, oldest first, for the history timeline. */
  protected readonly timeline = computed(() =>
    [...(this.profile()?.enrolments ?? [])].sort((a, b) => a.academicYear.localeCompare(b.academicYear)),
  );

  protected readonly enrolmentColumns: DataTableColumn<StudentEnrolmentDto>[] = [
    { key: 'academicYear', header: $localize`:@@students.colYear:Academic year`, valueFn: (e) => e.academicYear },
    { key: 'level', header: $localize`:@@students.colLevel:Level`, valueFn: (e) => e.level },
  ];

  /** The admission checklist of the student's admission (EDP-29): each document, whether it is required, and whether it was received. */
  protected readonly documentColumns: DataTableColumn<StudentDocumentDto>[] = [
    { key: 'name', header: $localize`:@@students.colDocument:Document`, valueFn: (d) => d.name },
    {
      key: 'requirement', filter: true,
      header: $localize`:@@students.colRequirement:Requirement`,
      valueFn: (d) => (d.isCritical ? $localize`:@@students.requirementCritical:Required` : $localize`:@@students.requirementOptional:Optional`),
    },
    {
      key: 'status', filter: true,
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
    effect(() => {
      const id = this.id();
      untracked(() => {
        this.profile.set(null);
        this.load(id);
      });
    });
    effect(() => {
      const action = this.action();
      untracked(() => {
        this.tab.set(action === 'transfer' ? PROFILE_TABS.enrolments : action === 'withdraw' ? PROFILE_TABS.status : PROFILE_TABS.overview);
      });
    });
  }

  /** Reads the profile again, after a change on this page. */
  protected reload(): void {
    this.load(this.id());
  }

  private load(id: string): void {
    this.loadError.set(null);
    this.client.getProfile(id).subscribe({
      next: (p) => this.profile.set(p),
      error: (err) => this.loadError.set(problemMessages(err)[0] ?? ''),
    });
  }

  /** A date-only value from the API, as a local date for the calendarDate pipe. */
  protected day(value: Date): Date {
    return fromApiDate(value);
  }

  /** A yes or no flag, translated. */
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
}
