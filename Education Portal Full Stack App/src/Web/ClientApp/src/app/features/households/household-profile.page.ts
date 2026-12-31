import { ChangeDetectionStrategy, Component, computed, inject, input, OnInit, signal, TemplateRef, viewChild } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { Router } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { problemMessages } from '../../core/http/problem-details';
import { RightsService } from '../../core/rights/rights.service';
import { MODULE_CODES } from '../../core/modules/modules.service';
import { ConfirmDialogData } from '../../shared/components/confirm-dialog/confirm-dialog.component';
import { ConfirmationService } from '../../shared/components/confirm-dialog/confirmation.service';
import { AppIconComponent } from '../../shared/components/app-icon/app-icon.component';
import { FORM_DIALOG } from '../../shared/components/entity-form/form-dialog.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge/status-badge.component';
import { ToastService } from '../../shared/services/toast.service';
import { DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import {
  AccessRight,
  HouseholdGuardianDto,
  HouseholdProfileDto,
  HouseholdSiblingDto,
  HouseholdsClient,
  StudentDirectoryItemDto,
  StudentsClient,
} from '../../web-api-client';
import { AddHouseholdStudentData, AddHouseholdStudentDialog } from './add-household-student.dialog';
import { GuardianAuthorityDialog } from './guardian-authority.dialog';
import { RemoveHouseholdStudentData, RemoveHouseholdStudentDialog } from './remove-household-student.dialog';

/**
 * One household's profile (Students module, EDP-31): each guardian's link to each student with the four authority flags, and
 * the students. Staff add a student or remove one with a reason, and find a student's siblings by the guardian phone.
 */
@Component({
  selector: 'app-household-profile-page',
  imports: [MatButtonModule, MatCardModule, AppIconComponent, DataTableComponent, PageHeaderComponent, StatusBadgeComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './household-profile.page.html',
  styleUrl: './households.css',
})
export class HouseholdProfilePage implements OnInit {
  private readonly client = inject(HouseholdsClient);
  private readonly students = inject(StudentsClient);
  private readonly toast = inject(ToastService);
  private readonly auth = inject(AuthService);
  private readonly rights = inject(RightsService);
  private readonly dialog = inject(MatDialog);
  private readonly confirmation = inject(ConfirmationService);
  private readonly router = inject(Router);

  /** Only an administrator sets guardian authority. */
  protected readonly isAdministrator = this.auth.isAdministrator;

  /** The household's public id, from the route. */
  readonly id = input.required<string>();

  protected readonly profile = signal<HouseholdProfileDto | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly directory = signal<readonly StudentDirectoryItemDto[]>([]);
  protected readonly busy = signal(false);
  protected readonly actionErrors = signal<string[]>([]);

  /** Only an empty household can be deleted, by someone with the Students Delete right. */
  protected readonly canDelete = computed(
    () => this.profile()?.siblings?.length === 0 && this.rights.can(MODULE_CODES.students, AccessRight.Delete),
  );

  /** Adding, removing and matching a student need the Students Edit right, as on the server. */
  protected readonly canEdit = computed(() => this.rights.can(MODULE_CODES.students, AccessRight.Edit));

  /** Students of the school who are not in this household yet. */
  protected readonly candidates = computed(() => {
    const inHousehold = new Set((this.profile()?.siblings ?? []).map((s) => s.studentId));
    return this.directory().filter((s) => !inHousehold.has(s.id));
  });

  private readonly studentActionsCell = viewChild.required<TemplateRef<{ $implicit: HouseholdSiblingDto }>>('studentActionsCell');
  private readonly guardianActionsCell = viewChild.required<TemplateRef<{ $implicit: HouseholdGuardianDto }>>('guardianActionsCell');

  private readonly custodyCell = viewChild.required<TemplateRef<{ $implicit: HouseholdGuardianDto }>>('custodyCell');
  private readonly pickupCell = viewChild.required<TemplateRef<{ $implicit: HouseholdGuardianDto }>>('pickupCell');
  private readonly academicCell = viewChild.required<TemplateRef<{ $implicit: HouseholdGuardianDto }>>('academicCell');
  private readonly financialCell = viewChild.required<TemplateRef<{ $implicit: HouseholdGuardianDto }>>('financialCell');

  protected readonly guardianColumns = computed<DataTableColumn<HouseholdGuardianDto>[]>(() => [
    { key: 'guardianName', header: $localize`:@@households.gColGuardian:Guardian`, valueFn: (g) => g.guardianName },
    { key: 'studentName', header: $localize`:@@households.gColStudent:Student`, valueFn: (g) => g.studentName },
    { key: 'custody', filter: true, header: $localize`:@@households.gColCustody:Legal custody`, sortable: false, valueFn: (g) => this.yesNo(g.hasLegalCustody), cell: this.custodyCell() },
    { key: 'pickup', filter: true, header: $localize`:@@households.gColPickup:Can collect`, sortable: false, valueFn: (g) => this.yesNo(g.canCollectStudent), cell: this.pickupCell() },
    { key: 'academic', filter: true, header: $localize`:@@households.gColAcademic:Academic notices`, sortable: false, valueFn: (g) => this.yesNo(g.receivesAcademicNotices), cell: this.academicCell() },
    { key: 'financial', filter: true, header: $localize`:@@households.gColFinancial:Financial notices`, sortable: false, valueFn: (g) => this.yesNo(g.receivesFinancialNotices), cell: this.financialCell() },
    ...(this.isAdministrator()
      ? [{ key: 'actions', header: $localize`:@@households.colActions:Actions`, sortable: false, valueFn: () => '', cell: this.guardianActionsCell() }]
      : []),
  ]);

  protected readonly siblingColumns = computed<DataTableColumn<HouseholdSiblingDto>[]>(() => [
    { key: 'name', header: $localize`:@@households.sColName:Name`, valueFn: (s) => `${s.firstName} ${s.lastName}` },
    { key: 'classApplied', header: $localize`:@@households.sColClass:Class applied`, valueFn: (s) => s.classApplied },
    { key: 'currentLevel', header: $localize`:@@households.sColLevel:Current class`, valueFn: (s) => String(s.currentLevel ?? '') },
    { key: 'section', header: $localize`:@@households.sColSection:Section`, valueFn: (s) => s.section ?? '' },
    { key: 'status', filter: true, header: $localize`:@@households.sColStatus:Status`, valueFn: (s) => String(s.status) },
    { key: 'campuses', header: $localize`:@@households.sColCampuses:Campuses`, sortable: false, valueFn: (s) => s.campuses.join(', ') },
    ...(this.canEdit()
      ? [{ key: 'actions', header: $localize`:@@households.colActions:Actions`, sortable: false, valueFn: () => '', cell: this.studentActionsCell() }]
      : []),
  ]);

  ngOnInit(): void {
    this.load();
    this.loadDirectory();
  }

  private loadDirectory(): void {
    this.students.getDirectory(undefined, undefined, undefined, undefined, undefined, undefined, undefined).subscribe({
      next: (list) => this.directory.set(list),
      error: (err) => this.actionErrors.set(problemMessages(err)),
    });
  }

  protected load(): void {
    this.client.getHouseholdProfile(this.id()).subscribe({
      next: (p) => this.profile.set(p),
      error: (err) => this.loadError.set(problemMessages(err)[0] ?? ''),
    });
  }

  /** Places a student in this household, with a reason. */
  protected addStudent(): void {
    const data: AddHouseholdStudentData = { householdId: this.id(), candidates: this.candidates() };
    this.dialog.open<AddHouseholdStudentDialog, AddHouseholdStudentData, boolean>(AddHouseholdStudentDialog, { ...FORM_DIALOG, data }).afterClosed().subscribe((saved) => this.reloadAfter(saved));
  }

  /** Takes a student out of this household, with a reason. */
  protected removeStudent(student: HouseholdSiblingDto): void {
    const data: RemoveHouseholdStudentData = { householdId: this.id(), studentId: student.studentId, studentName: this.nameOf(student) };
    this.dialog.open<RemoveHouseholdStudentDialog, RemoveHouseholdStudentData, boolean>(RemoveHouseholdStudentDialog, { ...FORM_DIALOG, data }).afterClosed().subscribe((saved) => this.reloadAfter(saved));
  }

  /** Changes what a guardian may do for one student. */
  protected changeAuthority(link: HouseholdGuardianDto): void {
    this.dialog.open<GuardianAuthorityDialog, HouseholdGuardianDto, boolean>(GuardianAuthorityDialog, { ...FORM_DIALOG, data: link }).afterClosed().subscribe((saved) => {
      if (saved) {
        this.load();
      }
    });
  }

  protected authorityLabel(link: HouseholdGuardianDto): string {
    return $localize`:@@households.authorityLabel:Change what ${link.guardianName}:guardian: may do for ${link.studentName}:student:`;
  }

  protected removeLabel(student: HouseholdSiblingDto): string {
    return $localize`:@@households.removeLabel:Remove ${this.nameOf(student)}:name: from the household`;
  }

  private nameOf(student: HouseholdSiblingDto): string {
    return `${student.firstName} ${student.lastName}`;
  }

  private reloadAfter(saved: boolean | undefined): void {
    if (saved) {
      this.load();
      this.loadDirectory();
    }
  }

  /** Links the student to the household of a sibling who shares a guardian phone, when exactly one such household exists. */
  protected findSiblings(studentId: string): void {
    this.busy.set(true);
    this.actionErrors.set([]);
    this.client.autoLinkSiblings(studentId).subscribe({
      next: (result) => {
        this.busy.set(false);
        if (result.linked) {
          this.toast.success($localize`:@@households.siblingsLinked:Linked to the sibling's household.`);
          this.load();
        } else if (result.matchingHouseholds === 0) {
          this.toast.error($localize`:@@households.noSiblingHousehold:No sibling's household was found for this student.`);
        } else {
          this.toast.error($localize`:@@households.severalSiblingHouseholds:More than one household matches. Link the student by hand.`);
        }
      },
      error: (err) => {
        this.busy.set(false);
        this.actionErrors.set(problemMessages(err));
      },
    });
  }

  /** Asks first, then deletes the empty household and returns to the list. The server refuses one with students. */
  protected confirmDelete(): void {
    const data: ConfirmDialogData = {
      kind: 'delete',
      title: $localize`:@@households.deleteTitle:Delete this household?`,
      item: this.profile()?.code,
      message: $localize`:@@households.deleteMessage:The household has no students. It is removed for good.`,
      confirmLabel: $localize`:@@households.delete:Delete`,
    };
    this.confirmation.ask(data).subscribe((confirmed) => {
      if (confirmed === true) {
        this.deleteHousehold();
      }
    });
  }

  private deleteHousehold(): void {
    this.busy.set(true);
    this.actionErrors.set([]);
    this.client.deleteHousehold(this.id()).subscribe({
      next: () => {
        this.busy.set(false);
        this.toast.success($localize`:@@households.deleted:Household deleted.`);
        void this.router.navigate(['/households']);
      },
      error: (err) => {
        this.busy.set(false);
        this.actionErrors.set(problemMessages(err));
      },
    });
  }

  protected yesNo(value: boolean): string {
    return value ? $localize`:@@households.yes:Yes` : $localize`:@@households.no:No`;
  }
}
