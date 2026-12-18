import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { ToastService } from '../../shared/services/toast.service';
import { AttendanceRegisterSummaryDto, AttendanceStatus, DailyRegisterDto } from '../../web-api-client';
import { dateKey, fromApiDate } from '../academic-calendar/academic-calendar.logic';
import { AcademicsLookups } from '../academics/academics-lookups.service';
import { AttendanceMarkRequest, AttendanceRegisterApi } from './attendance-register.api';
import {
  ATTENDANCE_STATUSES,
  attendanceStatusLabel,
  countStatuses,
  notInFutureValidator,
  REMARKS_MAX_LENGTH,
  todayKey,
} from './attendance-register.logic';

/** A student's row in the roll: the saved or default status, and the remarks typed so far. */
interface RollRow {
  readonly studentId: string;
  readonly name: string;
  status: AttendanceStatus;
  remarks: string;
}

/**
 * The daily attendance register (EDP-33): a teacher opens a course's roll for a day, every student is Present by default,
 * the exceptions are changed and the register is saved. A date in the future and a closed period are refused, here as on the
 * server, and the saved registers of the course are listed below.
 */
@Component({
  selector: 'app-attendance-register-page',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    DataTableComponent,
    PageHeaderComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './attendance-register.page.html',
  styleUrl: '../academics/academics.css',
})
export class AttendanceRegisterPage implements OnInit {
  private readonly api = inject(AttendanceRegisterApi);
  private readonly toast = inject(ToastService);
  protected readonly lookups = inject(AcademicsLookups);

  protected readonly statuses = ATTENDANCE_STATUSES;
  protected readonly statusLabel = attendanceStatusLabel;
  protected readonly remarksMax = REMARKS_MAX_LENGTH;
  protected readonly today = todayKey();

  protected readonly form = inject(FormBuilder).group({
    courseId: ['', Validators.required],
    date: [this.today, [Validators.required, notInFutureValidator]],
  });

  /** The register opened, or null before one is opened. */
  protected readonly register = signal<DailyRegisterDto | null>(null);
  protected readonly rows = signal<readonly RollRow[]>([]);
  protected readonly history = signal<readonly AttendanceRegisterSummaryDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly busy = signal(false);

  protected readonly counts = computed(() => countStatuses(this.rows().map((row) => row.status)));
  protected readonly locked = computed(() => this.register()?.locked === true);
  protected readonly canSave = computed(() => this.register() !== null && !this.locked() && !this.busy() && this.rows().length > 0);

  protected readonly historyColumns: DataTableColumn<AttendanceRegisterSummaryDto>[] = [
    { key: 'date', header: $localize`:@@attendance.colDate:Date`, valueFn: (r) => dateKey(fromApiDate(r.date)) },
    { key: 'course', header: $localize`:@@attendance.colCourse:Course`, valueFn: (r) => r.courseName },
    { key: 'present', header: $localize`:@@attendance.statusPresent:Present`, valueFn: (r) => r.counts.present },
    { key: 'absent', header: $localize`:@@attendance.statusAbsent:Absent`, valueFn: (r) => r.counts.absent },
    { key: 'late', header: $localize`:@@attendance.statusLate:Late`, valueFn: (r) => r.counts.late },
    { key: 'percent', header: $localize`:@@attendance.colPercent:Attendance %`, valueFn: (r) => r.counts.percentage ?? '' },
  ];

  ngOnInit(): void {
    this.lookups.loadCourses();
  }

  /** Opens the register of the chosen course and day. A future date is refused before any request is sent. */
  protected open(): void {
    const value = this.form.getRawValue();
    this.form.markAllAsTouched();
    if (this.form.invalid) {
      return;
    }

    this.errors.set([]);
    this.loadError.set(null);
    this.busy.set(true);
    this.api.openRegister(value.courseId ?? '', value.date ?? '').subscribe({
      next: (register) => {
        this.busy.set(false);
        this.register.set(register);
        this.rows.set(
          register.students.map((student) => ({
            studentId: student.studentId,
            name: student.name,
            status: student.status,
            remarks: student.remarks ?? '',
          }))
        );
        this.loadHistory();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.register.set(null);
        this.rows.set([]);
        this.loadError.set(problemMessages(error)[0]);
      },
    });
  }

  /** Changes one student's status. Rows are found by student, so a change never sees a stale row. */
  protected setStatus(studentId: string, status: AttendanceStatus): void {
    this.rows.update((rows) => rows.map((r) => (r.studentId === studentId ? { ...r, status } : r)));
  }

  protected setRemarks(studentId: string, remarks: string): void {
    this.rows.update((rows) => rows.map((r) => (r.studentId === studentId ? { ...r, remarks } : r)));
  }

  /** Saves the statuses of the whole roll. The server refuses a closed period or a changed roll, and the errors show here. */
  protected save(): void {
    const register = this.register();
    if (!register || !this.canSave()) {
      return;
    }

    const value = this.form.getRawValue();
    const marks: AttendanceMarkRequest[] = this.rows().map((row) => ({
      studentId: row.studentId,
      status: row.status,
      remarks: row.remarks.trim() === '' ? undefined : row.remarks.trim(),
    }));

    this.busy.set(true);
    this.errors.set([]);
    this.api.saveRegister(register.courseId, value.date ?? '', marks).subscribe({
      next: () => {
        this.busy.set(false);
        this.toast.success($localize`:@@attendance.saved:Register saved.`);
        this.open();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }

  /** The saved registers of the course, shown under the roll. */
  private loadHistory(): void {
    const courseId = this.form.getRawValue().courseId ?? '';
    this.api.listRegisters(courseId, null, null).subscribe({
      next: (rows) => this.history.set(rows),
      error: () => this.history.set([]),
    });
  }

}
