import { ChangeDetectionStrategy, Component, computed, effect, inject, signal, untracked } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { problemMessages } from '../../core/http/problem-details';
import { CampusScopeService } from '../../core/campus/campus-scope.service';
import { DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { dateKey, fromApiDate } from '../academic-calendar/academic-calendar.logic';
import {
  StudentDirectoryItemDto,
  StudentEnrolmentDto,
  StudentProfileDto,
  StudentsClient,
} from '../../web-api-client';

/** A row of the student directory table. */
interface StudentRow {
  readonly id: string;
  readonly name: string;
  readonly classApplied: string;
  readonly admissionDate: string;
  readonly guardianPhone: string;
}

/** Joins a student's name parts, leaving out a missing middle name. */
export const fullName = (first: string, middle: string | null | undefined, last: string): string =>
  [first, middle, last].filter((part) => !!part && part.trim() !== '').join(' ');

/**
 * The student directory of the selected campus (Students module, EDP-30). Staff find a student by name or class and open
 * the student's overview with its enrolments. Read only: the server decides which campuses and records the user may see.
 */
@Component({
  selector: 'app-student-directory-page',
  imports: [MatCardModule, DataTableComponent, PageHeaderComponent, CalendarDatePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './student-directory.page.html',
  styleUrl: './student-directory.css',
})
export class StudentDirectoryPage {
  private readonly client = inject(StudentsClient);
  protected readonly campusScope = inject(CampusScopeService);

  protected readonly students = signal<readonly StudentDirectoryItemDto[]>([]);
  protected readonly loadError = signal<string | null>(null);
  protected readonly profile = signal<StudentProfileDto | null>(null);
  protected readonly profileError = signal<string | null>(null);

  protected readonly rows = computed<readonly StudentRow[]>(() =>
    this.students().map((s) => ({
      id: s.id,
      name: fullName(s.firstName, s.middleName, s.lastName),
      classApplied: s.classApplied,
      admissionDate: dateKey(fromApiDate(s.admissionDate)),
      guardianPhone: s.guardianPhone,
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

  protected readonly columns: DataTableColumn<StudentRow>[] = [
    { key: 'name', header: $localize`:@@students.colName:Name`, valueFn: (r) => r.name },
    { key: 'classApplied', header: $localize`:@@students.colClass:Class applied`, valueFn: (r) => r.classApplied },
    { key: 'admissionDate', header: $localize`:@@students.colAdmitted:Admitted`, sortable: false, valueFn: (r) => r.admissionDate },
    { key: 'guardianPhone', header: $localize`:@@students.colGuardianPhone:Guardian phone`, valueFn: (r) => r.guardianPhone },
  ];

  protected readonly enrolmentColumns: DataTableColumn<StudentEnrolmentDto>[] = [
    { key: 'academicYear', header: $localize`:@@students.colYear:Academic year`, valueFn: (e) => e.academicYear },
    { key: 'level', header: $localize`:@@students.colLevel:Level`, valueFn: (e) => e.level },
  ];

  constructor() {
    // Reload whenever the staff member picks another campus; the server still checks the campus on every request.
    effect(() => {
      const campusId = this.campusScope.selectedId();
      untracked(() => this.load(campusId));
    });
  }

  protected load(campusId: string): void {
    this.loadError.set(null);
    this.profile.set(null);
    this.client.getDirectory(undefined, campusId || undefined).subscribe({
      next: (list) => this.students.set(list),
      error: (err) => this.loadError.set(problemMessages(err)[0] ?? ''),
    });
  }

  protected open(row: StudentRow): void {
    this.profileError.set(null);
    this.client.getProfile(row.id).subscribe({
      next: (p) => this.profile.set(p),
      error: (err) => this.profileError.set(problemMessages(err)[0] ?? ''),
    });
  }
}
