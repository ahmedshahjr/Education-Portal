import { ChangeDetectionStrategy, Component, DestroyRef, computed, effect, inject, signal, TemplateRef, untracked, viewChild } from '@angular/core';
import { DOCUMENT } from '@angular/common';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { debounceTime } from 'rxjs';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatTooltipModule } from '@angular/material/tooltip';
import { ActivatedRoute, Router } from '@angular/router';
import { ToastService } from '../../shared/services/toast.service';
import { problemMessages } from '../../core/http/problem-details';
import { CampusScopeService } from '../../core/campus/campus-scope.service';
import { AppIconComponent } from '../../shared/components/app-icon/app-icon.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge/status-badge.component';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { FilterBarComponent, FilterChip } from '../../shared/components/filter-bar/filter-bar.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { dateKey, fromApiDate } from '../academic-calendar/academic-calendar.logic';
import { saveDownload } from '../../shared/files/save-file';
import {
  AccessRight,
  ClassLevel,
  Gender,
  StudentDirectoryItemDto,
  StudentsClient,
  SectionListItemDto,
  SectionsClient,
  StudentStatus,
} from '../../web-api-client';
import { CLASS_LEVELS, classLevelLabel } from '../school-page/school-page.labels';
import { RightsService } from '../../core/rights/rights.service';
import { MODULE_CODES } from '../../core/modules/modules.service';
import { fullName, hasLeftSchool, studentStatusLabel, studentStatusTone } from '../student-profile/student-labels';
import type { ProfileAction } from '../student-profile/student-profile.page';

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

/** What a row action opens. */
type RowAction = 'view' | ProfileAction;

/**
 * The student directory of the selected campus (Students module, EDP-30). Staff find a student by name or class and open
 * the student's page (/students/:id). Read only: the server decides which campuses and records the user may see.
 */
@Component({
  selector: 'app-student-directory-page',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatTooltipModule,
    AppIconComponent,
    DataTableComponent,
    StatusBadgeComponent,
    FilterBarComponent,
    PageHeaderComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './student-directory.page.html',
  styleUrl: './student-directory.css',
})
export class StudentDirectoryPage {
  protected readonly exportDisabledReason = $localize`:@@students.exportNeedsCampus:Choose a campus to export its students.`;
  protected readonly filterTick = signal(0);
  protected readonly activeFilterChips = computed<readonly FilterChip[]>(() => {
    this.filterTick();
    const v = this.filters.getRawValue();
    const chips: FilterChip[] = [];
    if (v.status) chips.push({ key: 'status', label: $localize`:@@students.filterStatus:Status`, value: this.statusLabel(v.status as StudentStatus) });
    if (v.grade) chips.push({ key: 'grade', label: $localize`:@@students.filterGrade:Grade`, value: this.gradeLabel(v.grade as ClassLevel) });
    if (v.gender) chips.push({ key: 'gender', label: $localize`:@@students.filterGender:Gender`, value: this.genderLabel(v.gender as Gender) });
    if (v.academicYear?.trim()) chips.push({ key: 'academicYear', label: $localize`:@@students.filterYear:Academic year`, value: v.academicYear.trim() });
    if (v.section) {
      const sec = this.sections().find((s) => s.sectionId === v.section);
      chips.push({ key: 'section', label: $localize`:@@students.filterSection:Section`, value: sec?.name ?? v.section });
    }
    return chips;
  });

  protected removeFilterChip(key: string): void {
    const ctrl = this.filters.get(key);
    if (ctrl) {
      ctrl.setValue('');
      this.filterTick.update((n) => n + 1);
    }
  }

  protected clearAllFilters(): void {
    this.filters.reset({ search: '', status: '', gender: '', academicYear: '', grade: '', section: '' });
    this.filterTick.update((n) => n + 1);
  }
  private readonly client = inject(StudentsClient);
  private readonly toast = inject(ToastService);
  private readonly document = inject(DOCUMENT);
  protected readonly campusScope = inject(CampusScopeService);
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

  private readonly router = inject(Router);
  protected readonly students = signal<readonly StudentDirectoryItemDto[]>([]);
  protected readonly loadError = signal<string | null>(null);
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

  private readonly statusCell = viewChild<TemplateRef<DataTableCellContext<StudentRow>>>('statusCell');
  private readonly actionsCell = viewChild<TemplateRef<DataTableCellContext<StudentRow>>>('actionsCell');
  protected readonly columns = computed<DataTableColumn<StudentRow>[]>(() => [
    { key: 'admissionNumber', header: $localize`:@@students.colAdmissionNumber:Admission #`, ltr: true, valueFn: (r) => r.admissionNumber },
    { key: 'name', header: $localize`:@@students.colName:Name`, valueFn: (r) => r.name },
    { key: 'campusName', filter: true, header: $localize`:@@students.colCampus:Campus`, valueFn: (r) => r.campusName },
    { key: 'gradeSection', header: $localize`:@@students.colGradeSection:Grade / Section`, valueFn: (r) => r.gradeSection },
    { key: 'rollNumber', header: $localize`:@@students.colRoll:Roll #`, valueFn: (r) => r.rollNumber },
    { key: 'admissionDate', header: $localize`:@@students.colAdmitted:Admitted`, sortable: false, valueFn: (r) => r.admissionDate },
    { key: 'guardianName', header: $localize`:@@students.colPrimaryGuardian:Primary guardian`, valueFn: (r) => r.guardianName },
    { key: 'guardianPhone', header: $localize`:@@students.colGuardianPhone:Guardian phone`, ltr: true, valueFn: (r) => r.guardianPhone },
    { key: 'status', header: $localize`:@@students.colStatus:Status`, valueFn: (r) => this.statusLabel(r.status), cell: this.statusCell() },
    { key: 'actions', header: $localize`:@@students.colActions:Actions`, sortable: false, valueFn: () => '', cell: this.actionsCell() },
  ]);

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

  protected readonly statusTone = studentStatusTone;
  protected readonly statusLabel = studentStatusLabel;

  /** Transfer shows for a student still at the school, to a user with the Academic setup Edit right. */
  protected canMove(row: StudentRow): boolean {
    return !hasLeftSchool(row.status) && this.rights.can(MODULE_CODES.academicSetup, AccessRight.Edit);
  }

  /** Withdraw shows for a student still at the school, to a user with the Students Edit right. */
  protected canWithdraw(row: StudentRow): boolean {
    return !hasLeftSchool(row.status) && this.rights.can(MODULE_CODES.students, AccessRight.Edit);
  }

  /** Opens the student on the tab the action works in. The button click must not count as a row click too. */
  protected act(event: Event, row: StudentRow, action: RowAction): void {
    event.stopPropagation();
    this.open(row, action === 'view' ? undefined : action);
  }

  protected open(row: StudentRow, action?: ProfileAction): void {
    void this.router.navigate(['/students', row.id], action ? { queryParams: { action } } : undefined);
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
}
