import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { DataLockSection, DataLocksClient, GrantPeriodUnlockCommand } from '../../web-api-client';
import { sectionLabel } from './data-locks.labels';
import { DEFAULT_UNLOCK_HOURS, MAX_UNLOCK_HOURS, REASON_MAX_LENGTH } from './data-locks.logic';

export interface DataLockUnlockData {
  readonly campusId: string;
  readonly campusName: string;
  readonly section: DataLockSection;
}

/** Opens a closed section for a short time, with a reason (EDP-6). The server needs the Approve right. */
@Component({
  selector: 'app-data-lock-unlock-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatInputModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './data-lock-unlock.dialog.html',
})
export class DataLockUnlockDialog {
  private readonly data = inject<DataLockUnlockData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<DataLockUnlockDialog, boolean>>(MatDialogRef);
  private readonly locks = inject(DataLocksClient);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly subject = `${sectionLabel(this.data.section)}, ${this.data.campusName}`;
  protected readonly maxReason = REASON_MAX_LENGTH;
  protected readonly maxHours = MAX_UNLOCK_HOURS;
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly form = inject(FormBuilder).nonNullable.group({
    hours: [DEFAULT_UNLOCK_HOURS, [Validators.required, Validators.pattern(/^\d+$/), Validators.min(1), Validators.max(MAX_UNLOCK_HOURS)]],
    reason: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(REASON_MAX_LENGTH)]],
  });

  protected save(): void {
    if (this.busy() || !readyToSave(this.form, this.host)) {
      return;
    }
    const { hours, reason } = this.form.getRawValue();
    this.busy.set(true);
    this.errors.set([]);
    this.locks
      .grantUnlock(
        undefined,
        new GrantPeriodUnlockCommand({ campusId: this.data.campusId, section: this.data.section, reason: reason.trim(), durationHours: hours }),
      )
      .subscribe({
        next: () => this.dialogRef.close(true),
        error: (error: unknown) => {
          this.busy.set(false);
          this.errors.set(problemMessages(error));
        },
      });
  }
}
