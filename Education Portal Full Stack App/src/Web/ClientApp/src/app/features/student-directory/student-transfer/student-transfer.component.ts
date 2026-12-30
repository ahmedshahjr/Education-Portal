import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MODULE_CODES } from '../../../core/modules/modules.service';
import { RightsService } from '../../../core/rights/rights.service';
import { FORM_DIALOG } from '../../../shared/components/entity-form/form-dialog.component';
import { AccessRight, EnrolmentStatus, StudentEnrolmentDto } from '../../../web-api-client';
import { StudentTransferData, StudentTransferDialog } from './student-transfer.dialog';

/** Offers to move the student to another class, to users with the Academic setup Edit right (EDP-30). */
@Component({
  selector: 'app-student-transfer',
  imports: [MatButtonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './student-transfer.component.html',
  styleUrl: './student-transfer.component.css',
})
export class StudentTransferComponent {
  private readonly rights = inject(RightsService);
  private readonly dialog = inject(MatDialog);

  /** The student's enrolments, as the profile shows them. */
  readonly studentEnrolments = input<readonly StudentEnrolmentDto[]>([]);
  /** Emitted after a transfer is saved, so the parent reloads the profile. */
  readonly transferred = output<void>();

  /** Only enrolments that are still in class can be moved. */
  protected readonly activeEnrolments = computed(() => this.studentEnrolments().filter((e) => e.status === EnrolmentStatus.Active));

  /** The screen shows only to users with the Academic setup Edit right (the server checks it again on every request). */
  protected readonly canTransfer = computed(() => this.rights.can(MODULE_CODES.academicSetup, AccessRight.Edit));

  protected transfer(): void {
    this.dialog
      .open<StudentTransferDialog, StudentTransferData, boolean>(StudentTransferDialog, { ...FORM_DIALOG, data: { enrolments: this.activeEnrolments() } })
      .afterClosed()
      .subscribe((saved) => {
        if (saved) {
          this.transferred.emit();
        }
      });
  }
}
