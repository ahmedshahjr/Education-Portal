import { ChangeDetectionStrategy, Component, computed, effect, inject, input, output, signal, untracked } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { problemMessages } from '../../core/http/problem-details';
import { MODULE_CODES } from '../../core/modules/modules.service';
import { RightsService } from '../../core/rights/rights.service';
import { FORM_DIALOG } from '../../shared/components/entity-form/form-dialog.component';
import { AccessRight, StudentLeavingBlockersDto, StudentLeavingClient, StudentProfileDto, StudentStatus } from '../../web-api-client';
import { StudentLeavingClearanceComponent } from '../student-directory/student-leaving-clearance/student-leaving-clearance.component';
import { hasLeftSchool } from './student-labels';
import { StudentStatusChangeData, StudentStatusChangeDialog } from './student-status-change.dialog';

/** Shows what still blocks a student from leaving, and offers to change the status (EDP-30). */
@Component({
  selector: 'app-student-status-change',
  imports: [MatButtonModule, StudentLeavingClearanceComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './student-status-change.component.html',
  styleUrl: './student-status-change.component.css',
})
export class StudentStatusChangeComponent {
  private readonly leaving = inject(StudentLeavingClient);
  private readonly dialog = inject(MatDialog);
  private readonly rights = inject(RightsService);

  readonly profile = input.required<StudentProfileDto>();
  /** The status the form starts with, when the user came here to do one thing (Withdraw). */
  readonly requestedStatus = input<StudentStatus | null>(null);
  readonly changed = output<void>();

  /** Changing a status needs the Students Edit right (the server checks it again). */
  protected readonly canChange = computed(() => this.rights.can(MODULE_CODES.students, AccessRight.Edit));
  /** What blocks the student from leaving. Null while it loads. */
  protected readonly clearance = signal<StudentLeavingBlockersDto | null>(null);
  protected readonly clearanceError = signal<string | null>(null);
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
  }

  private loadClearance(studentId: string): void {
    this.clearance.set(null);
    this.clearanceError.set(null);
    this.leaving.getLeavingClearance(studentId).subscribe({
      next: (blockers) => this.clearance.set(blockers),
      error: (err) => this.clearanceError.set(problemMessages(err)[0] ?? ''),
    });
  }

  protected changeStatus(): void {
    const data: StudentStatusChangeData = {
      profile: this.profile(),
      targets: this.allowedTargets(),
      status: this.requestedStatus() ?? this.allowedTargets()[0],
      clearance: this.clearance(),
    };
    this.dialog
      .open<StudentStatusChangeDialog, StudentStatusChangeData, boolean>(StudentStatusChangeDialog, { ...FORM_DIALOG, data })
      .afterClosed()
      .subscribe((saved) => {
        if (saved) {
          this.loadClearance(data.profile.id);
          this.changed.emit();
        }
      });
  }
}
