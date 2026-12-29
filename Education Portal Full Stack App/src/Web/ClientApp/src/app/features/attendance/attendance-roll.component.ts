import { ChangeDetectionStrategy, Component, computed, inject, input, linkedSignal, model, output } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { problemMessages } from '../../core/http/problem-details';
import { MODULE_CODES } from '../../core/modules/modules.service';
import { RightsService } from '../../core/rights/rights.service';
import { trackByStudent } from '../../shared/models/track-by-student';
import { ToastService } from '../../shared/services/toast.service';
import { AccessRight, AttendanceStatus, DailyRegisterDto } from '../../web-api-client';
import { AttendanceMarkRequest, AttendanceRegisterApi } from './attendance-register.api';
import {
  ATTENDANCE_STATUSES,
  AttendanceCorrectionReasonMaxLength,
  attendanceStatusLabel,
  countStatuses,
  REMARKS_MAX_LENGTH,
} from './attendance-register.logic';

/** A student's row in the roll: the saved or default status, and the remarks typed so far. */
interface RollRow {
  readonly studentId: string;
  readonly name: string;
  /** True when an approved leave covers the day, so the teacher sees why the student may be away. */
  readonly onApprovedLeave: boolean;
  /** The student's roll number in this class, or null when none is given. */
  readonly rollNumber: string | null;
  /** The status as saved (or Present when unsaved); a different status is a correction that needs a reason (EDP-34). */
  readonly savedStatus: AttendanceStatus;
  status: AttendanceStatus;
  remarks: string;
}

/** The roll of one opened register: the statuses are changed, saved, and the register locked or unlocked (EDP-33, EDP-34). */
@Component({
  selector: 'app-attendance-roll',
  imports: [MatTableModule, MatButtonModule, MatCardModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './attendance-roll.component.html',
  styleUrl: '../academics/academics.css',
})
export class AttendanceRollComponent {
  private readonly api = inject(AttendanceRegisterApi);
  private readonly toast = inject(ToastService);
  private readonly rights = inject(RightsService);

  readonly register = input.required<DailyRegisterDto>();
  readonly heading = input.required<string>();
  /** The day in the register form, as it is saved. */
  readonly date = input.required<string>();
  readonly busy = model.required<boolean>();
  readonly errors = model.required<readonly string[]>();
  /** The register was saved, locked or unlocked, so it is to be opened again. */
  readonly changed = output<void>();

  protected readonly trackByStudent = trackByStudent;
  protected readonly statuses = ATTENDANCE_STATUSES;
  protected readonly statusLabel = attendanceStatusLabel;
  protected readonly remarksMax = REMARKS_MAX_LENGTH;
  protected readonly correctionMax = AttendanceCorrectionReasonMaxLength;

  /** The roll as it is being edited; a newly opened register starts it again. */
  protected readonly rows = linkedSignal<readonly RollRow[]>(() =>
    this.register().students.map((student) => ({
      studentId: student.studentId,
      name: student.name,
      onApprovedLeave: student.onApprovedLeave,
      rollNumber: student.rollNumber ?? null,
      savedStatus: student.status,
      status: student.status,
      remarks: student.remarks ?? '',
    }))
  );

  /** The reason typed for the corrections of a saved register (EDP-34). */
  protected readonly correctionReason = linkedSignal({ source: this.register, computation: () => '' });
  /** The reason typed to unlock a locked register; kept in the lock history (EDP-34). */
  protected readonly unlockReason = linkedSignal({ source: this.register, computation: () => '' });

  protected readonly counts = computed(() => countStatuses(this.rows().map((row) => row.status)));
  protected readonly locked = computed(() => this.register().locked === true);
  /** Locking and unlocking need the Approve right; the server checks it again (EDP-34). */
  protected readonly canLock = computed(() => this.rights.can(MODULE_CODES.attendance, AccessRight.Approve));
  /** True while a principal has locked the saved register (EDP-34). */
  protected readonly registerLocked = computed(() => this.register().registerLocked === true);
  /** A saved register with a status changed needs a reason before it is saved (EDP-34). */
  protected readonly needsReason = computed(() => this.register().saved === true && this.rows().some((r) => r.status !== r.savedStatus));
  protected readonly canSave = computed(
    () =>
      !this.locked() &&
      !this.registerLocked() &&
      !this.busy() &&
      this.rows().length > 0 &&
      (!this.needsReason() || this.correctionReason().trim() !== '')
  );

  /** Changes one student's status. Rows are found by student, so a change never sees a stale row. */
  protected setStatus(studentId: string, status: AttendanceStatus): void {
    this.rows.update((rows) => rows.map((r) => (r.studentId === studentId ? { ...r, status } : r)));
  }

  protected setRemarks(studentId: string, remarks: string): void {
    this.rows.update((rows) => rows.map((r) => (r.studentId === studentId ? { ...r, remarks } : r)));
  }

  /** Saves the statuses of the whole roll. The server refuses a closed period or a changed roll, and the errors show here. */
  protected save(): void {
    if (!this.canSave()) {
      return;
    }

    const marks: AttendanceMarkRequest[] = this.rows().map((row) => ({
      studentId: row.studentId,
      status: row.status,
      remarks: row.remarks.trim() === '' ? undefined : row.remarks.trim(),
    }));

    this.busy.set(true);
    this.errors.set([]);
    const reason = this.needsReason() ? this.correctionReason().trim() : undefined;
    this.api.saveRegister(this.register().sectionId, this.date(), marks, reason).subscribe({
      next: () => {
        this.busy.set(false);
        this.toast.success($localize`:@@attendance.saved:Register saved.`);
        this.changed.emit();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }

  /** Locks the saved register so teachers cannot change it, or unlocks it. The principal's right is checked by the server. */
  protected toggleLock(): void {
    const register = this.register();
    if (!register.registerId) {
      return;
    }

    const locking = !this.registerLocked();
    const reason = this.unlockReason().trim();
    this.busy.set(true);
    this.api.setRegisterLock(register.registerId, locking, locking ? undefined : reason).subscribe({
      next: () => {
        this.busy.set(false);
        this.toast.success(locking ? $localize`:@@attendance.lockedToast:Register locked.` : $localize`:@@attendance.unlockedToast:Register unlocked.`);
        this.changed.emit();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
