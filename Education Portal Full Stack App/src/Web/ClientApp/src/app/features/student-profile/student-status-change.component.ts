import { ChangeDetectionStrategy, Component, computed, effect, inject, input, output, signal, untracked } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { ToastService } from '../../shared/services/toast.service';
import { ChangeStudentStatusCommand, StudentLeavingBlockersDto, StudentLeavingClient, StudentProfileDto, StudentStatus, StudentsClient } from '../../web-api-client';
import { fromApiDate } from '../academic-calendar/academic-calendar.logic';
import { StudentLeavingClearanceComponent } from '../student-directory/student-leaving-clearance/student-leaving-clearance.component';
import { hasLeftSchool, studentStatusLabel } from './student-labels';

/** The longest reason of a status change the server accepts (StudentStatusChange.ReasonMaxLength), repeated here for the form. */
export const STATUS_REASON_MAX_LENGTH = 500;

/** Changes a student's status, after showing what still blocks them from leaving (EDP-30). */
@Component({
  selector: 'app-student-status-change',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatDatepickerModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    StudentLeavingClearanceComponent,
  ],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './student-status-change.component.html',
  styleUrl: './student-status-change.component.css',
})
export class StudentStatusChangeComponent {
  private readonly client = inject(StudentsClient);
  private readonly leaving = inject(StudentLeavingClient);
  private readonly toast = inject(ToastService);

  readonly profile = input.required<StudentProfileDto>();
  /** The status the form starts with, when the user came here to do one thing (Withdraw). */
  readonly requestedStatus = input<StudentStatus | null>(null);
  readonly changed = output<void>();

  protected readonly reasonMax = STATUS_REASON_MAX_LENGTH;
  protected readonly statusLabel = studentStatusLabel;
  protected readonly statusForm = inject(FormBuilder).nonNullable.group({
    status: [StudentStatus.Suspended as StudentStatus, Validators.required],
    reason: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(STATUS_REASON_MAX_LENGTH)]],
    effectiveDate: [null as Date | null, Validators.required],
  });
  protected readonly statusErrors = signal<readonly string[]>([]);
  protected readonly statusBusy = signal(false);
  /** The status the form has chosen, read as a signal so the clearance check follows the choice. */
  private readonly chosenStatus = toSignal(this.statusForm.controls.status.valueChanges, { initialValue: this.statusForm.controls.status.value });
  /** What blocks the student from leaving. Null while it loads. */
  protected readonly clearance = signal<StudentLeavingBlockersDto | null>(null);
  protected readonly clearanceError = signal<string | null>(null);
  /** True when the chosen change is a withdrawal or transfer out and the student still has something to clear. */
  protected readonly blockedFromLeaving = computed(() => {
    const status = this.chosenStatus();
    const leaving = status === StudentStatus.Withdrawn || status === StudentStatus.TransferredOut;
    const blockers = this.clearance();
    return leaving && !!blockers && !blockers.canLeave;
  });

  /** The moves the server allows from the student's current status (Student.CanMoveTo), so the form offers only those. */
  protected readonly allowedTargets = computed<readonly StudentStatus[]>(() => {
    switch (this.profile().status) {
      case StudentStatus.Active:
        return [StudentStatus.Suspended, StudentStatus.Withdrawn, StudentStatus.TransferredOut];
      case StudentStatus.Suspended:
        return [StudentStatus.Active, StudentStatus.Withdrawn, StudentStatus.TransferredOut];
      default:
        return [];
    }
  });

  protected readonly hasLeft = computed(() => {
    const status = this.profile().status;
    return status !== undefined && hasLeftSchool(status);
  });

  constructor() {
    const id = computed(() => this.profile().id);
    effect(() => {
      const studentId = id();
      untracked(() => this.loadClearance(studentId));
    });
    effect(() => {
      const requested = this.requestedStatus();
      if (requested) {
        untracked(() => this.statusForm.controls.status.setValue(requested));
      }
    });
  }

  private loadClearance(studentId: string): void {
    this.clearance.set(null);
    this.clearanceError.set(null);
    this.leaving.getLeavingClearance(studentId).subscribe({
      next: (blockers) => this.clearance.set(blockers),
      error: (err) => this.clearanceError.set(problemMessages(err)[0] ?? ''),
    });
  }

  /** Sends the status change. The form repeats the server rules first: a reason, and an effective date not before admission. */
  protected changeStatus(): void {
    const p = this.profile();
    if (this.statusForm.invalid) {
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
          this.statusForm.reset({ status: StudentStatus.Suspended, reason: '', effectiveDate: null });
          this.loadClearance(p.id);
          this.changed.emit();
        },
        error: (err) => {
          this.statusBusy.set(false);
          this.statusErrors.set(problemMessages(err));
        },
      });
  }
}
