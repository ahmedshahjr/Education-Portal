import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { problemMessages } from '../../core/http/problem-details';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import { HouseholdGuardianDto, SetGuardianAuthorityCommand, UserDetailsClient } from '../../web-api-client';

/** Sets what one guardian may do for one student (EDP-31). Administrators only; the server checks it again. */
@Component({
  selector: 'app-guardian-authority-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatCheckboxModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './guardian-authority.dialog.html',
})
export class GuardianAuthorityDialog {
  /** The guardian's link to one student, with what the guardian may do now. */
  private readonly link = inject<HouseholdGuardianDto>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<GuardianAuthorityDialog, boolean>>(MatDialogRef);
  private readonly client = inject(UserDetailsClient);
  private readonly toast = inject(ToastService);

  protected readonly subject = `${this.link.guardianName} (${this.link.studentName})`;
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly form = inject(FormBuilder).nonNullable.group({
    hasLegalCustody: this.link.hasLegalCustody,
    canCollectStudent: this.link.canCollectStudent,
    receivesAcademicNotices: this.link.receivesAcademicNotices,
    receivesFinancialNotices: this.link.receivesFinancialNotices,
  });

  protected save(): void {
    if (this.busy()) {
      return;
    }
    this.busy.set(true);
    this.errors.set([]);
    const { guardianId, studentId } = this.link;
    const command = new SetGuardianAuthorityCommand({ parentId: guardianId, studentId, ...this.form.getRawValue() });
    this.client.setGuardianAuthority(guardianId, studentId, command).subscribe({
      next: () => {
        this.toast.success($localize`:@@households.authoritySaved:Guardian authority saved.`);
        this.dialogRef.close(true);
      },
      error: (problem: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(problem));
      },
    });
  }
}
